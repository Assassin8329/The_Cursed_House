using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class ChaseAndKill : MonoBehaviour
{
    public DeathVideo deathVideo;

    NavMeshAgent agent;
    MonsterAnimator monsterAnimator;
    bool dead;
    float stunnedUntil;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        monsterAnimator = GetComponent<MonsterAnimator>();
        if (monsterAnimator == null) monsterAnimator = GetComponentInChildren<MonsterAnimator>(true);

        if (deathVideo == null)
            deathVideo = FindFirstObjectByType<DeathVideo>();
    }

    public void Stun(float duration)
    {
        if (dead || duration <= 0f) return;
        stunnedUntil = Mathf.Max(stunnedUntil, Time.time + duration);
        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
    }

    void Update()
    {
        if (!dead && Time.time >= stunnedUntil && agent != null && agent.isOnNavMesh && agent.isStopped)
            agent.isStopped = false;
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
