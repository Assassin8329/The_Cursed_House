using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class ChaseAndKill : MonoBehaviour
{
    public DeathVideo deathVideo;

    NavMeshAgent agent;
    bool dead;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        if (deathVideo == null)
            deathVideo = FindFirstObjectByType<DeathVideo>();
    }

    // Called by MonsterChase on catch. Does not move the ghost.
    public void Kill()
    {
        if (dead) return;
        dead = true;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        GhostAudio ghostAudio = GetComponent<GhostAudio>();
        if (ghostAudio != null) ghostAudio.enabled = false;

        GameFlow.SilenceAll();

        if (deathVideo != null) deathVideo.Play();
    }
}