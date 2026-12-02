using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class ChaseAndKill : MonoBehaviour
{
    public Transform target;
    public float touchDistance = 1.5f;
    public DeathVideo deathVideo;

    NavMeshAgent agent;
    bool dead;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    void Update()
    {
        if (dead || target == null) return;

        agent.SetDestination(target.position);

        if (Vector3.Distance(transform.position, target.position) < touchDistance)
            Die();
    }

    void Die()
{
    dead = true;
    agent.isStopped = true;

    GhostAudio ghost = GetComponent<GhostAudio>();
    if (ghost != null) ghost.enabled = false;

    GameFlow.SilenceAll();

    if (deathVideo != null) deathVideo.Play();
}
}