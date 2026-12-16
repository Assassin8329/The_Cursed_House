using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class GrannyChaser : MonoBehaviour
{
    enum State { Patrol, Chase, Search }

    [Header("Target")]
    [SerializeField] Transform player;
    [SerializeField] Transform eyes;

    [Header("Awareness")]
    [Tooltip("On = always knows where you are and chases from anywhere. Off = uses sight and hearing.")]
    [SerializeField] bool alwaysAware = false;
    [SerializeField] float sightRange = 15f;
    [SerializeField] float hearRange = 6f;
    [SerializeField] float fieldOfView = 120f;
    [SerializeField] float loseSightTime = 4f;
    [SerializeField] LayerMask obstacleMask = ~0;

    [Header("Still Player Detection")]
    [Tooltip("How long the player must stay in roughly the same spot before the ghost hunts them.")]
    [SerializeField, Min(0f)] float stillPlayerAttackDelay = 5f;
    [Tooltip("Movement smaller than this distance does not reset the stillness timer.")]
    [SerializeField, Min(0f)] float stillPlayerMovementTolerance = 0.15f;

    [Header("Speed")]
    [SerializeField] float walkSpeed = 2f;
    [Tooltip("Chase speed when only one ghost is active (level 1).")]
    [SerializeField] float levelOneChaseSpeed = 2.5f;
    [Tooltip("Chase speed when more than one ghost is active (level 2 and later).")]
    [SerializeField] float levelTwoPlusChaseSpeed = 3f;
    [Tooltip("Degrees per second. Higher = turns faster.")]
    [SerializeField] float turnSpeed = 720f;

    [Header("Pathing")]
    [SerializeField] float repathInterval = 0.2f;
    [Tooltip("How far ahead to predict the player's movement, in seconds.")]
    [SerializeField] float predictTime = 0.6f;
    [SerializeField] float sampleRadius = 5f;
    [SerializeField] float patrolRadius = 10f;
    [Tooltip("World-space patrol points, in the order the ghost should visit them.")]
    [SerializeField] Vector3[] patrolPoints;
    [SerializeField] bool loopPatrol = true;
    int patrolPointIndex;

    [Header("Teleport / Catch")]
    [Tooltip("If the player is farther than this, the ghost teleports closer.")]
    [SerializeField] float teleportDistance = 100f;
    [SerializeField] float teleportLandDistance = 15f;
    [SerializeField] float catchDistance = 1.2f;

    [Header("Debug")]
    [Tooltip("On = prints path/agent state to the Console once a second.")]
    [SerializeField] bool debugLog = true;

    NavMeshAgent agent;
    ChaseAndKill killer;
    NavMeshPath path;
    State state = State.Patrol;
    Vector3 lastKnownPos;
    Vector3 lastPlayerPos;
    Vector3 playerVel;
    float lostTimer;
    float repathTimer;
    float nextForcedRepath;
    float nextDebugTime;
    float stillPlayerTimer;
    Vector3 stillPlayerAnchor;
    bool caught;
    bool dormant;
    bool provokedByStillness;
    float stunnedUntil;
    float chaseSpeed;

    public bool IsStunned => Time.time < stunnedUntil;

    public void Stun(float duration)
    {
        if (caught || duration <= 0f) return;
        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + duration);
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
    }

    /// <summary>Current horizontal movement speed, exposed for animation drivers.</summary>
    public float MovementSpeed => agent != null && agent.isOnNavMesh
        ? HorizontalSpeed(agent.velocity)
        : 0f;
    public float WalkSpeed => walkSpeed;
    public float ChaseSpeed => chaseSpeed;

    static float HorizontalSpeed(Vector3 velocity)
    {
        velocity.y = 0f;
        return velocity.magnitude;
    }

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        killer = GetComponent<ChaseAndKill>();
        path = new NavMeshPath();

        if (player == null)
        {
            var found = GameObject.FindWithTag("Player");
            if (found) player = found.transform;
        }
        if (eyes == null) eyes = transform;
    }

    void Start()
    {
        agent.updateRotation = false;
        agent.angularSpeed = 1000f;
        agent.acceleration = 40f;

        if (player)
        {
            lastPlayerPos = player.position;
            stillPlayerAnchor = player.position;
        }

        // GameFlow enables the ghosts for the current level in Start. Wait one
        // frame so the active ghost count reflects that level before choosing speed.
        StartCoroutine(SetLevelChaseSpeed());

        if (dormant)
        {
            agent.isStopped = true;
            agent.ResetPath();
            return;
        }

        if (alwaysAware) SetChase();
        else PickPatrolPoint();
    }

    System.Collections.IEnumerator SetLevelChaseSpeed()
    {
        yield return null;

        int activeGhosts = 0;
        foreach (GrannyChaser ghost in FindObjectsByType<GrannyChaser>(FindObjectsSortMode.None))
            if (ghost.isActiveAndEnabled) activeGhosts++;

        chaseSpeed = activeGhosts > 1 ? levelTwoPlusChaseSpeed : levelOneChaseSpeed;
    }

    void Update()
    {
        if (caught || player == null) return;

        if (dormant)
        {
            if (agent != null && agent.isOnNavMesh && !agent.isStopped)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
            return;
        }

        if (IsStunned)
        {
            if (agent != null && agent.isOnNavMesh) agent.isStopped = true;
            return;
        }

        float dist = Vector3.Distance(transform.position, player.position);

        DebugTick(dist);

        // Never stay off the mesh. Without this the ghost can freeze here forever.
        if (!EnsureOnNavMesh()) return;

        if (dist > teleportDistance)
        {
            TeleportNearPlayer();
            dist = Vector3.Distance(transform.position, player.position);
        }

        if (dist <= catchDistance)
        {
            Catch();
            return;
        }

        UpdatePlayerVelocity();
        UpdateStillPlayerTimer();
        bool canSee = CanSeePlayer();
        var playerController = player.GetComponent<FpsHorrorKit.FpsController>();
        bool playerIsCrouching = playerController != null && playerController.IsCrouching;

        if (canSee)
        {
            lastKnownPos = player.position;
            lostTimer = loseSightTime;
        }

        // Crouching silences the player. If the ghost cannot currently see them,
        // resume the patrol route instead of searching the last heard location.
        if (playerIsCrouching && !canSee && state != State.Patrol)
        {
            state = State.Patrol;
            lostTimer = 0f;
            agent.isStopped = false;
            PickPatrolPoint();
        }

        if ((alwaysAware || provokedByStillness) && state != State.Chase) SetChase();

        switch (state)
        {
            case State.Patrol:
                agent.isStopped = false;
                agent.speed = walkSpeed;
                if (canSee) SetChase();
                else if (!agent.pathPending && agent.remainingDistance < 0.5f) PickPatrolPoint();
                break;

            case State.Chase:
                agent.isStopped = false;
                agent.speed = chaseSpeed;

                if (alwaysAware || provokedByStillness || canSee)
                {
                    repathTimer -= Time.deltaTime;
                    bool arrivedFar = ArrivedButNotCaught(dist);

                    if (repathTimer <= 0f || (arrivedFar && Time.time >= nextForcedRepath))
                    {
                        repathTimer = repathInterval;
                        nextForcedRepath = Time.time + Mathf.Max(0.1f, repathInterval * 0.5f);
                        RepathSmart();
                    }
                }
                else
                {
                    lostTimer -= Time.deltaTime;
                    if (lostTimer <= 0f)
                    {
                        state = State.Search;
                        agent.SetDestination(lastKnownPos);
                    }
                }
                break;

            case State.Search:
                agent.isStopped = false;
                agent.speed = walkSpeed;
                if (canSee || provokedByStillness) SetChase();
                else if (!agent.pathPending && agent.remainingDistance < 0.5f)
                {
                    state = State.Patrol;
                    PickPatrolPoint();
                }
                break;
        }

        TurnTowardMovement();
    }

    void SetChase()
    {
        state = State.Chase;
        lostTimer = loseSightTime;
        repathTimer = 0f;
    }

    public void SetDormant(bool value)
    {
        dormant = value;
        if (!value)
        {
            provokedByStillness = true;
            if (player != null) lastKnownPos = player.position;
            if (agent != null && agent.isOnNavMesh) agent.isStopped = false;
            SetChase();
        }
        else if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
    }

    void UpdateStillPlayerTimer()
    {
        Vector3 playerPosition = player.position;
        Vector3 offset = playerPosition - stillPlayerAnchor;
        offset.y = 0f;

        if (offset.magnitude > stillPlayerMovementTolerance)
        {
            stillPlayerAnchor = playerPosition;
            stillPlayerTimer = 0f;
            return;
        }

        stillPlayerTimer += Time.deltaTime;
        if (!provokedByStillness && stillPlayerTimer >= stillPlayerAttackDelay)
        {
            provokedByStillness = true;
            lastKnownPos = playerPosition;
            SetChase();
        }
    }

    bool CanSeePlayer()
    {
        Vector3 aim = player.position + Vector3.up * 1f;
        Vector3 toPlayer = aim - eyes.position;
        float dist = toPlayer.magnitude;

        if (dist > sightRange) return false;

        bool inView = Vector3.Angle(eyes.forward, toPlayer) < fieldOfView * 0.5f;
        var controller = player.GetComponent<FpsHorrorKit.FpsController>();
        bool close = dist <= hearRange && (controller == null || !controller.IsCrouching);
        if (!inView && !close) return false;

        if (Physics.Raycast(eyes.position, toPlayer.normalized, out RaycastHit hit, dist,
                            obstacleMask, QueryTriggerInteraction.Ignore))
        {
            return hit.transform == player || hit.transform.IsChildOf(player);
        }

        return true;
    }

    // Smooths the player's velocity so prediction does not jitter.
    void UpdatePlayerVelocity()
    {
        float dt = Mathf.Max(Time.deltaTime, 0.0001f);
        Vector3 raw = (player.position - lastPlayerPos) / dt;
        raw.y = 0f;
        playerVel = Vector3.Lerp(playerVel, raw, 10f * dt);
        lastPlayerPos = player.position;
    }

    // Tries the predicted position and the real position.
    // Picks whichever gives the shorter complete route.
    void RepathSmart()
    {
        // A stopped agent ignores its path, so clear that before every repath.
        agent.isStopped = false;

        if (!EnsureOnNavMesh()) return;

        Vector3 predicted = player.position + playerVel * predictTime;

        bool okPredicted = NavMesh.SamplePosition(predicted, out NavMeshHit hitP, sampleRadius, NavMesh.AllAreas);
        bool okReal = NavMesh.SamplePosition(player.position, out NavMeshHit hitR, sampleRadius, NavMesh.AllAreas);

        if (!okReal)
            okReal = NavMesh.SamplePosition(player.position, out hitR, sampleRadius * 4f, NavMesh.AllAreas);

        // The player is nowhere near the mesh: let Unity path straight at them.
        if (!okReal)
        {
            agent.SetDestination(player.position);
            return;
        }

        Vector3 goal = hitR.position;
        float bestLen = float.MaxValue;
        bool found = false;

        if (okPredicted && TryPath(hitP.position, out float lenP))
        {
            goal = hitP.position;
            bestLen = lenP;
            found = true;
        }

        if (TryPath(hitR.position, out float lenR) && lenR < bestLen)
        {
            goal = hitR.position;
            found = true;
        }

        // No complete route. Use a partial one toward the real player.
        if (!found)
        {
            NavMesh.CalculatePath(agent.nextPosition, hitR.position, NavMesh.AllAreas, path);
            if (path.corners.Length > 1)
            {
                // Walk as close as we are allowed to get, then repath.
                Vector3 closest = path.corners[path.corners.Length - 1];
                if (!agent.SetDestination(closest)) agent.SetDestination(hitR.position);
            }
            else
            {
                // Already pressed against the blockage: aim straight at the player.
                agent.SetDestination(hitR.position);
            }
            return;
        }

        NavMesh.CalculatePath(agent.nextPosition, goal, NavMesh.AllAreas, path);

        if (path.status == NavMeshPathStatus.PathInvalid)
        {
            // Never hand the agent an invalid path. It would go dead and stop moving.
            agent.SetDestination(goal);
            return;
        }
        agent.SetPath(path);
    }

    bool TryPath(Vector3 goal, out float length)
    {
        length = 0f;
        if (!NavMesh.CalculatePath(agent.nextPosition, goal, NavMesh.AllAreas, path)) return false;
        if (path.status != NavMeshPathStatus.PathComplete) return false;

        length = PathLength(path);
        return true;
    }

    float PathLength(NavMeshPath p)
    {
        float total = 0f;
        for (int i = 1; i < p.corners.Length; i++)
            total += Vector3.Distance(p.corners[i - 1], p.corners[i]);
        return total;
    }

    // Keeps the agent usable. Warps it back onto the mesh if it ever leaves it,
    // so one bad frame can never leave the ghost frozen for good.
    bool EnsureOnNavMesh()
    {
        if (agent.isOnNavMesh) return true;

        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas) &&
            agent.Warp(hit.position))
            return true;

        if (player != null &&
            NavMesh.SamplePosition(player.position, out hit, 10f, NavMesh.AllAreas) &&
            agent.Warp(hit.position))
            return true;

        return false;
    }

    // True when the agent has used up its path but the player is still out of reach.
    bool ArrivedButNotCaught(float dist)
    {
        if (agent.pathPending || !agent.hasPath) return false;
        if (dist <= catchDistance) return false;

        return agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, 0.5f);
    }

    void DebugTick(float dist)
    {
        if (!debugLog || Time.unscaledTime < nextDebugTime) return;

        nextDebugTime = Time.unscaledTime + 1f;

        Debug.Log($"[GrannyChaser] state={state} distToPlayer={dist:F2} " +
                  $"remainingDistance={agent.remainingDistance:F2} " +
                  $"pathStatus={agent.path.status} hasPath={agent.hasPath} " +
                  $"isStopped={agent.isStopped} velocity={agent.velocity.magnitude:F2} " +
                  $"isOnNavMesh={agent.isOnNavMesh}", this);
    }

    // Faces the next corner on the route. Falls back to facing the player.
    void TurnTowardMovement()
    {
        Vector3 look;

        if (agent.hasPath && agent.steeringTarget != transform.position)
            look = agent.steeringTarget - transform.position;
        else if (player)
            look = player.position - transform.position;
        else
            return;

        look.y = 0f;
        if (look.sqrMagnitude < 0.01f) return;

        Quaternion want = Quaternion.LookRotation(look);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * Time.deltaTime);
    }

    void TeleportNearPlayer()
    {
        Vector3 dir = transform.position - player.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;

        Vector3 wanted = player.position + dir.normalized * teleportLandDistance;

        if (NavMesh.SamplePosition(wanted, out NavMeshHit hit, 10f, NavMesh.AllAreas))
        {
            agent.Warp(hit.position);
            repathTimer = 0f;
        }
    }

    void PickPatrolPoint()
    {
        if (patrolPoints != null && patrolPoints.Length > 0)
        {
            for (int attempt = 0; attempt < patrolPoints.Length; attempt++)
            {
                int index = patrolPointIndex;
                patrolPointIndex = loopPatrol
                    ? (patrolPointIndex + 1) % patrolPoints.Length
                    : Mathf.Min(patrolPointIndex + 1, patrolPoints.Length - 1);

                Vector3 point = patrolPoints[index];
                if (NavMesh.SamplePosition(point, out NavMeshHit patrolHit, sampleRadius, NavMesh.AllAreas))
                {
                    agent.SetDestination(patrolHit.position);
                    return;
                }
            }
        }

        Vector3 random = transform.position + Random.insideUnitSphere * patrolRadius;
        random.y = transform.position.y;

        if (NavMesh.SamplePosition(random, out NavMeshHit hit, patrolRadius, NavMesh.AllAreas))
            agent.SetDestination(hit.position);
    }

    void Catch()
    {
        caught = true;
        agent.isStopped = true;
        agent.ResetPath();

        if (killer != null) killer.Kill();
        else enabled = false;
    }
}
