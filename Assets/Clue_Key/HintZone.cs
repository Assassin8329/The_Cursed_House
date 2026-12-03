using UnityEngine;

[RequireComponent(typeof(Collider))]
public class HintZone : MonoBehaviour
{
    public HintManager hints;
    [TextArea] public string message;
    bool used;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (used || !other.CompareTag("Player")) return;
        used = true;
        hints.ShowZoneHint(message);
    }
}