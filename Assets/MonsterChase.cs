using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Animator))]
public class EnemyChase : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Drag any object here")]
    public Transform target;

    [Header("Movement")]
    public float speed = 3.5f;

    [Header("Detection")]
    public float chaseRange = 15f;
    public float killDistance = 1.2f;

    [Header("Model")]
    [Tooltip("The visible model that holds the Animator. Auto-found under this object when left empty.")]
    public Transform model;

    [Tooltip("Plants the model's feet on the floor at start so he does not sink into it.")]
    public bool snapToFloor = true;

    [Tooltip("Fine-tune the feet height in metres. Positive lifts the model.")]
    public float modelYOffset = 0f;

    [Header("On Catch")]
    [Tooltip("Drag objects here. Pick a function for each.")]
    public UnityEvent onCatch;

    NavMeshAgent agent;
    Animator anim;
    bool caught;

    // Must match the parameter names in Full_Animation.controller (they are case sensitive).
    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int AttackHash = Animator.StringToHash("Attack");

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = speed;

        anim = FindModelAnimator();
        if (anim)
        {
            // The NavMeshAgent moves this object, so the model must not apply its own
            // root motion on top of it, otherwise he drifts and sinks into the floor.
            anim.applyRootMotion = false;
            anim.updateMode = AnimatorUpdateMode.Normal;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        if (snapToFloor) SnapModelOnFloor();
    }

    // The real Animator lives on the model child, not on this object, so look for it there.
    Animator FindModelAnimator()
    {
        if (model)
        {
            Animator found = model.GetComponent<Animator>();
            if (!found) found = model.GetComponentInChildren<Animator>(true);
            if (found)
            {
                model = found.transform;
                return found;
            }
        }

        Animator own = GetComponent<Animator>();
        if (own && own.runtimeAnimatorController)
        {
            model = own.transform;
            return own;
        }

        Animator best = null;
        foreach (Animator candidate in GetComponentsInChildren<Animator>(true))
        {
            if (candidate == own) continue;
            if (candidate.runtimeAnimatorController && candidate.avatar)
            {
                best = candidate;
                break;
            }
            if (!best) best = candidate;
        }

        if (best)
        {
            model = best.transform;
            return best;
        }

        return own;
    }

    // Measures the model's rendered bounds and moves it so the lowest point sits on the
    // navmesh floor. Works regardless of where the FBX pivot happens to be.
    void SnapModelOnFloor()
    {
        if (!model || model == transform) return;

        bool hasBounds = false;
        float lowest = float.PositiveInfinity;
        float highest = float.NegativeInfinity;

        foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
            lowest = Mathf.Min(lowest, r.bounds.min.y);
            highest = Mathf.Max(highest, r.bounds.max.y);
            hasBounds = true;
        }

        // Nothing measurable to snap to.
        if (!hasBounds || highest - lowest < 0.01f) return;

        float scaleY = transform.lossyScale.y;
        if (Mathf.Approximately(scaleY, 0f)) return;

        // The navmesh surface sits one baseOffset below this transform.
        float floorY = transform.position.y - agent.baseOffset + modelYOffset;

        Vector3 local = model.localPosition;
        local.y += (floorY - lowest) / scaleY;
        model.localPosition = local;
    }

    void Update()
    {
        bool hasController = anim && anim.runtimeAnimatorController != null;

        if (!target)
        {
            if (hasController) anim.SetFloat(SpeedHash, 0f);
            return;
        }

        if (caught)
        {
            if (hasController) anim.SetFloat(SpeedHash, 0f);
            return;
        }

        agent.speed = speed;

        float dist = Vector3.Distance(transform.position, target.position);

        if (dist <= killDistance)
        {
            caught = true;
            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }

            FaceTarget();

            if (hasController)
            {
                anim.SetFloat(SpeedHash, 0f);
                anim.SetTrigger(AttackHash);
            }

            onCatch.Invoke();
            return;
        }

        if (agent.isOnNavMesh)
        {
            agent.isStopped = false;

            if (dist <= chaseRange)
                agent.SetDestination(target.position);
            else
                agent.ResetPath();
        }

        // Normalized 0 to 1 so the Animator blend tree (0 = idle, 1 = walk) works.
        if (hasController)
            anim.SetFloat(SpeedHash, Mathf.Clamp01(agent.velocity.magnitude / Mathf.Max(speed, 0.01f)));
    }

    void FaceTarget()
    {
        Vector3 dir = target.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return;

        transform.rotation = Quaternion.LookRotation(dir);

        if (agent)
        {
            agent.velocity = Vector3.zero;
            agent.updateRotation = false;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, chaseRange);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, killDistance);
    }
}
