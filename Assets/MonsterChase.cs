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

    [Header("On Catch")]
    [Tooltip("Drag objects here. Pick a function for each.")]
    public UnityEvent onCatch;

    NavMeshAgent agent;
    Animator anim;
    bool caught;

    static readonly int SpeedHash = Animator.StringToHash("speed");
    static readonly int AttackHash = Animator.StringToHash("Attack");

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponent<Animator>();
        agent.speed = speed;
    }

    void Update()
    {
        if (!target) return;

        bool hasController = anim && anim.runtimeAnimatorController != null;

        if (caught)
        {
            if (hasController) anim.SetFloat(SpeedHash, 0f);
            return;
        }

        float dist = Vector3.Distance(transform.position, target.position);

        if (dist <= killDistance)
        {
            caught = true;
            agent.isStopped = true;
            if (hasController)
            {
                anim.SetFloat(SpeedHash, 0f);
                anim.SetTrigger(AttackHash);
            }
            onCatch.Invoke();
            return;
        }

        if (dist <= chaseRange)
        {
            agent.isStopped = false;
            agent.SetDestination(target.position);
        }
        else
        {
            agent.ResetPath();
        }

        // Normalized 0 to 1 so the Animator threshold (0.1) works
        if (hasController)
            anim.SetFloat(SpeedHash, agent.velocity.magnitude / speed);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, chaseRange);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, killDistance);
    }
}