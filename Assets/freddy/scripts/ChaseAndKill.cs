using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class ChaseAndKill : MonoBehaviour
{
    public DeathVideo deathVideo;

    NavMeshAgent agent;
    MonsterAnimator monsterAnimator;
    bool dead;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        monsterAnimator = GetComponent<MonsterAnimator>();
        if (monsterAnimator == null) monsterAnimator = GetComponentInChildren<MonsterAnimator>(true);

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

        float attackDuration = monsterAnimator != null ? monsterAnimator.PlayAttack() : 0f;
        if (attackDuration <= 0f)
        {
            PlayDeath();
            return;
        }

        StartCoroutine(PlayDeathAfterAttack(attackDuration));
    }

    System.Collections.IEnumerator PlayDeathAfterAttack(float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration && monsterAnimator != null && !monsterAnimator.IsAttackFinished())
        {
            elapsed += Time.deltaTime;
            yield return null;
        }
        if (monsterAnimator != null) monsterAnimator.FinishAttack();
        PlayDeath();
    }

    void PlayDeath()
    {
        if (deathVideo != null) deathVideo.Play();
        else Debug.LogError("ChaseAndKill: no DeathVideo was found or assigned.", this);
    }
}
