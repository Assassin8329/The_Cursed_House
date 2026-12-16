using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HintManager : MonoBehaviour
{
    public float showSeconds = 5f;
    public int totalHints = 3;

    int found;
    Coroutine current;
    TMP_Text text;

    public bool AllHintsFound => found >= totalHints;
    public int FoundCount => found;
    public bool FirstHintFound => found > 0;
    void Awake()
    {
        BuildUI();
    }

    void BuildUI()
    {
        var canvasObj = new GameObject("HintCanvas");
        canvasObj.transform.SetParent(transform, false);
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObj.AddComponent<CanvasScaler>();

        var textObj = new GameObject("HintText");
        textObj.transform.SetParent(canvasObj.transform, false);
        text = textObj.AddComponent<TextMeshProUGUI>();
        text.fontSize = 36;
        text.alignment = TextAlignmentOptions.Bottom;
        text.color = Color.white;

        var rect = textObj.transform as RectTransform;
        rect.anchorMin = new Vector2(0.1f, 0.1f);
        rect.anchorMax = new Vector2(0.9f, 0.3f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        textObj.SetActive(false);
    }

    void Start()
    {
        found = 0;
        Show("Find the key. You have two minutes.");
    }

    void Update()
    {
        if (GameFlow.IsAnyVideoPlaying && text != null && text.gameObject.activeSelf)
        {
            if (current != null) StopCoroutine(current);
            current = null;
            text.gameObject.SetActive(false);
        }
    }

    public void ShowZoneHint(string message)
    {
        found++;
        Show(message);
    }

    public void Show(string message)
    {
        if (GameFlow.IsAnyVideoPlaying)
        {
            if (current != null) StopCoroutine(current);
            current = null;
            if (text != null) text.gameObject.SetActive(false);
            return;
        }
        if (current != null) StopCoroutine(current);
        current = StartCoroutine(ShowRoutine(message));
    }

    IEnumerator ShowRoutine(string message)
    {
        text.text = message;
        text.gameObject.SetActive(true);
        yield return new WaitForSeconds(showSeconds);
        text.gameObject.SetActive(false);
    }
}
