using UnityEngine;

[RequireComponent(typeof(Collider))]
public class KeyLocationText : MonoBehaviour
{
    [TextArea(2, 4)]
    public string message = "The key is here... but something else is down here with you.";

    private bool shown;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (shown || !other.CompareTag("Player")) return;

        FpsHorrorKit.HorrorTextHUD hud = FindFirstObjectByType<FpsHorrorKit.HorrorTextHUD>();
        if (hud != null)
        {
            hud.Show(message);
            shown = true;
            return;
        }

        HintManager hints = FindFirstObjectByType<HintManager>();
        if (hints != null)
        {
            hints.Show(message);
            shown = true;
            return;
        }

        Debug.LogWarning($"{name}: no horror text HUD or HintManager found in the scene.", this);
    }
}
