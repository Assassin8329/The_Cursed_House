using System.Collections;
using UnityEngine;
using TMPro;

public class HintManager : MonoBehaviour
{
    public TMP_Text hintText;
    public float showSeconds = 5f;
    public int totalHints = 3;

    int found;
    Coroutine current;

    public bool AllHintsFound => found >= totalHints;

    void Start()
    {
        // Hint 1: shown when the game starts
        found = 1;
        Show("Find the key. You have two minutes.");
    }

    // Called by HintZone triggers (hints 2 and 3)
    public void ShowZoneHint(string message)
    {
        found++;
        Show(message);
    }

    public void Show(string message)
    {
        if (current != null) StopCoroutine(current);
        current = StartCoroutine(ShowRoutine(message));
    }

    IEnumerator ShowRoutine(string message)
    {
        hintText.text = message;
        hintText.gameObject.SetActive(true);
        yield return new WaitForSeconds(showSeconds);
        hintText.gameObject.SetActive(false);
    }
}