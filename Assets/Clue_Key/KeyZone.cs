using UnityEngine;

[RequireComponent(typeof(Collider))]
public class KeyZone : MonoBehaviour
{
    [SerializeField] GameObject keyVisual;
    public bool requireHints = true;
    public string gateMessage = "Something is still hidden.";

    bool taken;
    bool keyVisible;
    HintManager hints;

    void Awake()
    {
        hints = FindFirstObjectByType<HintManager>();
        if (keyVisual == null)
            keyVisual = FindStartZoneKey();

        SetKeyVisible(!requireHints || (hints != null && hints.AllHintsFound));
        if (keyVisual == null)
            Debug.LogWarning("KeyZone: assign the key child from StartZone to Key Visual, or name the child 'Key'.", this);
    }

    void Update()
    {
        if (!taken && !keyVisible && (!requireHints || (hints != null && hints.AllHintsFound)))
            SetKeyVisible(true);
    }

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        Debug.Log($"KeyZone touched by {other.name}, tag={other.tag}", this);

        if (taken || !other.CompareTag("Player")) return;

        if (hints == null) hints = FindFirstObjectByType<HintManager>();

        if (requireHints && (hints == null || !hints.AllHintsFound))
        {
            if (hints != null)
                hints.Show($"{gateMessage} Hints: {hints.FoundCount}/{hints.totalHints}");
            return;
        }

        taken = true;
        SetKeyVisible(false);
        Key.Take();

        if (hints != null) hints.Show("Got the key. Return to the basement entrance in the starting hallway to escape.");
        gameObject.SetActive(false);
    }

    void SetKeyVisible(bool visible)
    {
        keyVisible = visible;
        if (keyVisual != null && keyVisual.activeSelf != visible)
            keyVisual.SetActive(visible);
    }

    GameObject FindStartZoneKey()
    {
        TimerZone[] timerZones = FindObjectsByType<TimerZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (TimerZone timerZone in timerZones)
        {
            if (timerZone.mode != TimerZone.Mode.StartTimer) continue;

            foreach (Transform child in timerZone.GetComponentsInChildren<Transform>(true))
            {
                if (child == timerZone.transform) continue;
                if (child.name.ToLowerInvariant().Contains("key"))
                    return child.gameObject;
            }
        }

        return null;
    }
}
