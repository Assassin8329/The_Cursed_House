using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class ClueFrameTrigger : MonoBehaviour
{
    string message;
    HintManager hints;
    bool used;

    void Awake()
    {
        hints = FindFirstObjectByType<HintManager>();

        SphereCollider trigger = GetComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.25f;
    }

    public void SetMessage(string clueMessage)
    {
        message = clueMessage;
    }

    void OnTriggerEnter(Collider other)
    {
        if (used || !other.CompareTag("Player")) return;

        if (hints == null)
        {
            Debug.LogWarning($"{name}: no HintManager in scene", this);
            return;
        }

        used = true;
        hints.ShowZoneHint(message);
    }
}
