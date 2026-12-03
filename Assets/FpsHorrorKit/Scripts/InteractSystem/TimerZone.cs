using UnityEngine;

[RequireComponent(typeof(Collider))]
public class TimerZone : MonoBehaviour
{
    public enum Mode { StartTimer, Exit }
    public Mode mode;

    public string noKeyMessage = "The door is locked. Find the key.";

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

        if (!Key.HasKey)
        {
            FindFirstObjectByType<HintManager>().Show(noKeyMessage);
            return;
        }

        used = true;
        FindFirstObjectByType<EscapeTimer>().StopTimer();
        FindFirstObjectByType<WinSequence>().Play();
    }
}