using UnityEngine;

[RequireComponent(typeof(Collider))]
public class KeyZone : MonoBehaviour
{
    [Tooltip("Optional visible key model, when it is separate from this pickup trigger.")]
    public Transform keyVisual;

    public bool requireHints = true;
    public string gateMessage = "Something is still hidden.";

    bool taken;
    Vector3 keyVisualOffset;

    void Awake()
    {
        if (keyVisual != null)
            keyVisualOffset = keyVisual.position - transform.position;
    }

    public void MoveTo(Vector3 position)
    {
        transform.position = position;
        if (keyVisual != null)
            keyVisual.position = position + keyVisualOffset;
    }

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        Debug.Log($"KeyZone touched by {other.name}, tag={other.tag}", this);

        if (taken || !other.CompareTag("Player")) return;

        var hints = FindFirstObjectByType<HintManager>();

        if (requireHints && hints != null && !hints.AllHintsFound)
        {
            hints.Show($"{gateMessage} Hints: {hints.FoundCount}/{hints.totalHints}");
            return;
        }

        taken = true;
        Key.Take();

        if (hints != null) hints.Show("Got the key. Return to the basement entrance in the starting hallway to escape.");
        gameObject.SetActive(false);
    }
}
