using UnityEngine;

/// <summary>Marks a safe room position where a clue or key may appear.</summary>
public class ClueKeySpawnPoint : MonoBehaviour
{
    [Tooltip("Room name used in the hint shown when the key is found by the clues.")]
    public string roomName = "room";

    [Header("Spawn Options")]
    public bool canSpawnClue = true;
    public bool canSpawnKey;
    [Tooltip("If enabled, keep one clue at this position every run (for example, the kitchen).")]
    public bool keepClueHere;

    [TextArea]
    [Tooltip("Optional message shown when this clue appears. Leave blank for a generated room message.")]
    public string clueMessage;
}
