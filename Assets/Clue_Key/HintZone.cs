using UnityEngine;

[RequireComponent(typeof(Collider))]
public class HintZone : MonoBehaviour
{
    public HintManager hints;
    [TextArea] public string message;
    bool used;

    void Awake()
    {
        if (!hints) hints = FindFirstObjectByType<HintManager>();
    }

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (hints == null)
        {
            Debug.LogWarning($"{name}: no HintManager in scene", this);
            return;
        }

        if (used)
        {
            // Redisplay the hint on every visit without counting it as a new clue.
            hints.Show(message);
            return;
        }

        used = true;
        hints.ShowZoneHint(message);
    }
}
