using UnityEngine;

[RequireComponent(typeof(Collider))]
public class KeyZone : MonoBehaviour
{
    public bool requireHints = true;
    public string gateMessage = "Something is still hidden.";

    bool taken;
    bool keyVisible;
    HintManager hints;
    Renderer[] keyVisuals;
    Material generatedKeyMaterial;

    void Awake()
    {
        hints = FindFirstObjectByType<HintManager>();
        keyVisuals = GetComponentsInChildren<Renderer>(true);
        if (keyVisuals.Length == 0)
            CreateKeyVisual();

        SetKeyVisible(!requireHints || (hints != null && hints.AllHintsFound));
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
        if (keyVisuals == null) return;
        foreach (Renderer keyRenderer in keyVisuals)
            if (keyRenderer != null) keyRenderer.enabled = visible;
    }

    void CreateKeyVisual()
    {
        Shader shader = Shader.Find("HDRP/Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) return;

        generatedKeyMaterial = new Material(shader);
        generatedKeyMaterial.color = new Color(1f, 0.72f, 0.12f);
        if (generatedKeyMaterial.HasProperty("_Metallic"))
            generatedKeyMaterial.SetFloat("_Metallic", 0.75f);
        if (generatedKeyMaterial.HasProperty("_Smoothness"))
            generatedKeyMaterial.SetFloat("_Smoothness", 0.8f);

        Collider trigger = GetComponent<Collider>();
        Vector3 center = trigger != null
            ? transform.InverseTransformPoint(trigger.bounds.center)
            : Vector3.zero;

        CreateKeyPart("KeyHead", PrimitiveType.Sphere, center + new Vector3(0f, 0f, -0.42f),
            new Vector3(0.34f, 0.34f, 0.12f));
        CreateKeyPart("KeyShaft", PrimitiveType.Cube, center + new Vector3(0f, 0f, 0.08f),
            new Vector3(0.11f, 0.11f, 0.86f));
        CreateKeyPart("KeyToothOne", PrimitiveType.Cube, center + new Vector3(0f, 0f, 0.35f),
            new Vector3(0.2f, 0.11f, 0.12f));
        CreateKeyPart("KeyToothTwo", PrimitiveType.Cube, center + new Vector3(0f, 0f, 0.62f),
            new Vector3(0.17f, 0.11f, 0.12f));
        keyVisuals = GetComponentsInChildren<Renderer>(true);
    }

    void CreateKeyPart(string partName, PrimitiveType shape, Vector3 localPosition, Vector3 localScale)
    {
        GameObject part = GameObject.CreatePrimitive(shape);
        part.name = partName;
        part.transform.SetParent(transform, false);
        part.transform.localPosition = localPosition;
        part.transform.localRotation = Quaternion.identity;
        part.transform.localScale = localScale;

        Collider partCollider = part.GetComponent<Collider>();
        if (partCollider != null)
        {
            partCollider.enabled = false;
            Destroy(partCollider);
        }

        Renderer partRenderer = part.GetComponent<Renderer>();
        partRenderer.sharedMaterial = generatedKeyMaterial;
    }

    void OnDestroy()
    {
        if (generatedKeyMaterial != null) Destroy(generatedKeyMaterial);
    }
}
