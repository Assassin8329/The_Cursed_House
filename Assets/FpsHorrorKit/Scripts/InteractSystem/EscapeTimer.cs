using UnityEngine;
using UnityEngine.Events;
using TMPro;

public class EscapeTimer : MonoBehaviour
{
    public float duration = 120f;
    public TMP_Text display;
    public UnityEvent onTimeout;

    private float remaining;
    private bool running;
    private bool fired;

    void Start()
    {
        remaining = duration;
        running = true;
    }

    void Update()
    {
        if (!running) return;

        remaining -= Time.deltaTime;
        if (remaining < 0f) remaining = 0f;

        UpdateDisplay();

        if (remaining <= 0f && !fired)
        {
            fired = true;
            running = false;
            onTimeout.Invoke();
        }
    }

    public void StopTimer()
    {
        running = false;
    }

    void UpdateDisplay()
    {
        if (!display) return;

        int minutes = Mathf.FloorToInt(remaining / 60f);
        int seconds = Mathf.FloorToInt(remaining % 60f);
        display.text = $"{minutes:00}:{seconds:00}";
    }
}