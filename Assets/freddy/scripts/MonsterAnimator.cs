using UnityEngine;
using UnityEngine.AI;

/// <summary>Drives Dreadbear's locomotion and attack animations from its NavMeshAgent.</summary>
[DisallowMultipleComponent]
public class MonsterAnimator : MonoBehaviour
{
    [SerializeField] Animator animator;
    [SerializeField] NavMeshAgent agent;
    [SerializeField] GrannyChaser chaseBehaviour;
    [SerializeField] float walkSpeed = 2f;
    [SerializeField] float runSpeed = 5f;
    [SerializeField, Min(0f)] float dampTime = 0.3f;
    [SerializeField] string idleState = "Idle";
    [SerializeField] string walkState = "Walk";
    [SerializeField] string runState = "Run";
    [SerializeField] string attackState = "Punch";

    [SerializeField] string speedParameter = "speed";
    static readonly int AttackHash = Animator.StringToHash("Attack");

    public bool IsPlayingAttack { get; private set; }
    Vector3 previousPosition;
    float measuredSpeed;
    int SpeedHash => Animator.StringToHash(speedParameter);

    void Awake()
    {
        ResolveReferences();
        previousPosition = transform.position;
    }

    void ResolveReferences()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>(true);
        if (agent == null) agent = GetComponentInParent<NavMeshAgent>();
        if (agent == null) agent = GetComponentInChildren<NavMeshAgent>(true);

        if (chaseBehaviour == null) chaseBehaviour = GetComponentInParent<GrannyChaser>();
        if (chaseBehaviour == null) chaseBehaviour = GetComponentInChildren<GrannyChaser>(true);

        if (animator == null)
            Debug.LogError("MonsterAnimator: no child Animator was found.", this);
    }

    void Update()
    {
        float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
        measuredSpeed = (transform.position - previousPosition).magnitude / deltaTime;
        previousPosition = transform.position;

        if (animator == null || IsPlayingAttack) return;

        float speed = chaseBehaviour != null ? chaseBehaviour.MovementSpeed : GetMovementSpeed();
        float walk = chaseBehaviour != null ? chaseBehaviour.WalkSpeed : walkSpeed;
        float run = Mathf.Max(walk + 0.01f, chaseBehaviour != null ? chaseBehaviour.ChaseSpeed : runSpeed);
        // Smooth the source once, then pass it directly to the blend tree.
        // Using desiredVelocity here causes visible popping during repaths.
        float blendSpeed = speed < 0.08f ? 0f : speed;
        bool hasSpeedParameter = HasParameter(SpeedHash, AnimatorControllerParameterType.Float);
        if (hasSpeedParameter)
            animator.SetFloat(SpeedHash, blendSpeed, dampTime, Time.deltaTime);

        // If there is no float blend parameter, switch among named states only
        // when the speed crosses a meaningful threshold.
        string desiredState = speed < 0.08f ? idleState : speed < walk * 1.35f ? walkState : runState;
        if (!hasSpeedParameter && HasState(desiredState))
        {
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (!state.IsName(desiredState) && !animator.IsInTransition(0))
                animator.CrossFadeInFixedTime(desiredState, 0.2f);
        }
    }

    float GetMovementSpeed()
    {
        if (agent != null)
        {
            return agent.isOnNavMesh ? agent.velocity.magnitude : measuredSpeed;
        }

        return measuredSpeed;
    }

    /// <summary>Starts the punch and returns its expected duration in seconds.</summary>
    public float PlayAttack()
    {
        if (animator == null) ResolveReferences();
        if (animator == null) return 0f;

        IsPlayingAttack = true;

        if (HasParameter(AttackHash, AnimatorControllerParameterType.Trigger))
            animator.SetTrigger(AttackHash);
        else if (HasState(attackState))
            animator.CrossFade(attackState, 0.08f);
        else
        {
            Debug.LogError("MonsterAnimator: add an Attack trigger or a Punch state to the Animator Controller.", this);
            IsPlayingAttack = false;
            return 0f;
        }

        if (HasState(attackState))
        {
            // Trigger transitions begin on the Animator's next evaluation.
            // Return a safe fallback; ChaseAndKill waits for the state to finish.
            return 5f;
        }

        return 1.5f;
    }

    public void FinishAttack()
    {
        IsPlayingAttack = false;
        if (animator == null) return;

        if (HasParameter(AttackHash, AnimatorControllerParameterType.Trigger))
            animator.ResetTrigger(AttackHash);

        float speed = agent != null && agent.isOnNavMesh ? agent.velocity.magnitude : 0f;
        if (HasParameter(SpeedHash, AnimatorControllerParameterType.Float))
            animator.SetFloat(SpeedHash, speed, dampTime, Time.deltaTime);
    }

    public bool IsAttackFinished()
    {
        if (animator == null) return true;
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        bool isPunch = state.IsName(attackState);
        return !isPunch || (state.normalizedTime >= 1f && !animator.IsInTransition(0));
    }

    bool HasParameter(int hash, AnimatorControllerParameterType type)
    {
        foreach (AnimatorControllerParameter parameter in animator.parameters)
            if (parameter.nameHash == hash && parameter.type == type) return true;
        return false;
    }

    bool HasState(string stateName)
    {
        return !string.IsNullOrEmpty(stateName) && animator.HasState(0, Animator.StringToHash(stateName));
    }
}
