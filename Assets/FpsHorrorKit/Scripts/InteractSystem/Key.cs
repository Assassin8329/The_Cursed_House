using UnityEngine;

public class Key : MonoBehaviour
{
    public static bool HasKey { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetKey()
    {
        HasKey = false;
    }

    public static void Take()
    {
        HasKey = true;
        Debug.Log("Key taken");
        FindFirstObjectByType<EscapeTimer>()?.StartTimer();
    }
}