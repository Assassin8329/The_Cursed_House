using UnityEngine;

[RequireComponent(typeof(Collider))]
public class KeyZone : MonoBehaviour
{
    public bool requireHints = true;
    public string gateMessage = "Something is still hidden.";

    bool taken;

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

        if (hints != null) hints.Show("Got the key. Go to the exit. In the Basement.");
        gameObject.SetActive(false);
    }
}