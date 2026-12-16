using UnityEngine;

/// <summary>Wakes the level-four basement ghosts when the player enters the basement.</summary>
public class BasementGhostWakeTrigger : MonoBehaviour
{
    GrannyChaser[] basementGhosts;
    bool triggered;

    public void Initialize(GrannyChaser[] ghosts)
    {
        basementGhosts = ghosts;
    }

    void OnTriggerEnter(Collider other)
    {
        if (triggered || (other.GetComponentInParent<FpsHorrorKit.FpsController>() == null &&
                          !other.transform.root.CompareTag("Player")))
            return;

        triggered = true;
        foreach (GrannyChaser ghost in basementGhosts)
        {
            if (ghost != null && ghost.isActiveAndEnabled)
                ghost.SetDormant(false);
        }

        gameObject.SetActive(false);
    }
}
