using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class ClueFrameTrigger : MonoBehaviour
{
    static int sequenceLevel = -1;
    static int firstFoundFrame = -1;

    int level;
    int frameIndex;
    string firstClueMessage;
    string keyMessage;
    string riddleMessage;
    HintManager hints;
    bool used;

    void Awake()
    {
        hints = FindFirstObjectByType<HintManager>();

        SphereCollider trigger = GetComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.25f;
        TintPlaneChildrenBrown();
    }

    void TintPlaneChildrenBrown()
    {
        Color brown = new Color(0.45f, 0.28f, 0.14f);
        Renderer[] childRenderers = GetComponentsInChildren<Renderer>(true);
        MaterialPropertyBlock properties = new MaterialPropertyBlock();

        foreach (Renderer childRenderer in childRenderers)
        {
            if (childRenderer == null || !childRenderer.gameObject.name.StartsWith("Plane", System.StringComparison.OrdinalIgnoreCase))
                continue;

            properties.Clear();
            bool hasColorProperty = false;
            foreach (Material material in childRenderer.sharedMaterials)
            {
                if (material == null) continue;
                if (material.HasProperty("_BaseColor"))
                {
                    properties.SetColor("_BaseColor", brown);
                    hasColorProperty = true;
                }
                if (material.HasProperty("_Color"))
                {
                    properties.SetColor("_Color", brown);
                    hasColorProperty = true;
                }
            }

            if (hasColorProperty) childRenderer.SetPropertyBlock(properties);
        }
    }

    public static void BeginLevel(int newLevel)
    {
        sequenceLevel = newLevel;
        firstFoundFrame = -1;
    }

    public void SetSequence(int clueLevel, int index, string firstMessage, string secondMessage)
    {
        level = clueLevel;
        frameIndex = index;
        firstClueMessage = firstMessage;
        keyMessage = secondMessage;
        used = false;
    }

    public void SetRiddle(int clueLevel, int index, string message)
    {
        level = clueLevel;
        frameIndex = index;
        riddleMessage = message;
        used = false;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        if (hints == null)
        {
            Debug.LogWarning($"{name}: no HintManager in scene", this);
            return;
        }

        if (sequenceLevel != level)
            BeginLevel(level);

        if (!string.IsNullOrEmpty(riddleMessage))
        {
            if (used) hints.Show(riddleMessage);
            else
            {
                used = true;
                hints.ShowZoneHint(riddleMessage);
            }
            return;
        }

        if (used)
        {
            hints.Show(firstFoundFrame == frameIndex ? firstClueMessage : keyMessage);
            return;
        }

        used = true;
        if (firstFoundFrame < 0)
        {
            firstFoundFrame = frameIndex;
            hints.ShowZoneHint(firstClueMessage);
        }
        else if (firstFoundFrame != frameIndex)
        {
            hints.ShowZoneHint(keyMessage);
        }
    }
}
