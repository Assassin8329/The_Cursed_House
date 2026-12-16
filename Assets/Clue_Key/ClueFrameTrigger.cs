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
