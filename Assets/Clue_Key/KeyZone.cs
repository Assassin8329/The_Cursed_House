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
    Vector3 keyVisualOffset;

    void Awake()
    {
        hints = FindFirstObjectByType<HintManager>();
        if (keyVisual == null)
            keyVisual = FindStartZoneKey();

        if (keyVisual != null)
        {
            keyVisualOffset = keyVisual.transform.position - transform.position;
            TintKeyGold();
        }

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

    public void SetKeyLocation(Vector3 worldPosition)
    {
        transform.position = worldPosition;
        if (keyVisual != null)
            keyVisual.transform.position = worldPosition + keyVisualOffset;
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

    void TintKeyGold()
    {
        Color gold = new Color(1f, 0.72f, 0.12f);
        MaterialPropertyBlock properties = new MaterialPropertyBlock();
        foreach (Renderer keyRenderer in keyVisual.GetComponentsInChildren<Renderer>(true))
        {
            if (keyRenderer == null) continue;

            properties.Clear();
            Material material = keyRenderer.sharedMaterial;
            if (material != null && material.HasProperty("_BaseColor"))
                properties.SetColor("_BaseColor", gold);
            if (material != null && material.HasProperty("_Color"))
                properties.SetColor("_Color", gold);
            keyRenderer.SetPropertyBlock(properties);
        }
    }
}
