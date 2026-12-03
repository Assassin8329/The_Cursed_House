using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class TimerZone : MonoBehaviour
{
    public enum Mode { StartTimer, Exit }
    public Mode mode;

    public float quitDelay = 5f;
    public string winMessage = "You escaped.";

    bool used;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (used || !other.CompareTag("Player")) return;

        if (mode == Mode.StartTimer)
        {
            used = true;
            FindFirstObjectByType<EscapeTimer>().StartTimer();
            return;
        }

        // Exit mode: only counts if the key is owned
        var inv = other.GetComponent<KeyInventory>();
        if (inv == null) inv = FindFirstObjectByType<KeyInventory>();
        if (inv == null || !inv.HasKey) return;

        used = true;
        FindFirstObjectByType<EscapeTimer>().StopTimer();
        FindFirstObjectByType<HintManager>().Show(winMessage);
        StartCoroutine(QuitAfterDelay());
    }

    IEnumerator QuitAfterDelay()
    {
        yield return new WaitForSeconds(quitDelay);
        EscapeTimer.QuitGame();
    }
}