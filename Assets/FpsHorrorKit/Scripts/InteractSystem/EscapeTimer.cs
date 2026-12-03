using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

public class EscapeTimer : MonoBehaviour
{
    public float duration = 15f;
    public UnityEvent onTimeout;

    float remaining;
    bool running;
    bool fired;
    TMP_Text text;

    void Awake()
    {
        BuildUI();
    }

    void BuildUI()
    {
        var canvasObj = new GameObject("TimerCanvas");
        canvasObj.transform.SetParent(transform, false);
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObj.AddComponent<CanvasScaler>();

        var textObj = new GameObject("TimerText");
        textObj.transform.SetParent(canvasObj.transform, false);
        text = textObj.AddComponent<TextMeshProUGUI>();
        text.fontSize = 48;
        text.alignment = TextAlignmentOptions.TopRight;
        text.color = Color.red;

        var rect = textObj.transform as RectTransform;
        rect.anchorMin = new Vector2(0.6f, 0.85f);
        rect.anchorMax = new Vector2(0.98f, 0.98f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        textObj.SetActive(false);
    }

    public void StartTimer()
    {
        if (running || fired) return;

        remaining = duration;
        running = true;
        text.gameObject.SetActive(true);
    }

    public void StopTimer()
    {
        running = false;
        text.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!running) return;

        remaining -= Time.deltaTime;
        if (remaining < 0f) remaining = 0f;

        int seconds = Mathf.CeilToInt(remaining);
        text.text = $"{seconds / 60:00}:{seconds % 60:00}";

        if (remaining <= 0f && !fired)
        {
            fired = true;
            running = false;
            text.gameObject.SetActive(false);
            onTimeout.Invoke();
            QuitGame();
        }
    }

    public static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}