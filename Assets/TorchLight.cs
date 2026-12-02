using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class TorchToggle : MonoBehaviour
{
    [SerializeField] Light torchLight;
    [SerializeField] float hintSeconds = 6f;

    TMP_Text hint;
    float timer;
    bool torchOn;

    void Start()
    {
        torchLight.enabled = false;
        hint = CreateHint();
        timer = hintSeconds;
    }

    void Update()
    {
        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            torchOn = !torchOn;
            torchLight.enabled = torchOn;
            HideHint();
        }

        if (hint && hint.gameObject.activeSelf)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f) HideHint();
        }
    }

    void HideHint()
    {
        if (hint) hint.gameObject.SetActive(false);
    }

    TMP_Text CreateHint()
    {
        var canvasGO = new GameObject("TorchHintCanvas");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var textGO = new GameObject("TorchHint");
        textGO.transform.SetParent(canvasGO.transform, false);

        var t = textGO.AddComponent<TextMeshProUGUI>();
        t.text = "Press T for torch";
        t.fontSize = 22;
        t.alignment = TextAlignmentOptions.Top;
        t.color = new Color(1f, 1f, 1f, 0.8f);

        var rt = t.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -20f);
        rt.sizeDelta = new Vector2(400f, 40f);

        return t;
    }
}