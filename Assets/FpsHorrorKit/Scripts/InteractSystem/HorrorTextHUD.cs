namespace FpsHorrorKit
{
    using System.Collections;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>Screen-space horror text HUD. It is created automatically by PlayerInteract.</summary>
    public class HorrorTextHUD : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset horrorFont;
        [SerializeField, Min(1f)] private float displaySeconds = 3.5f;

        private TextMeshProUGUI label;
        private CanvasGroup group;
        private Coroutine displayRoutine;

        private void Update()
        {
            if (GameFlow.IsAnyVideoPlaying && label != null && label.gameObject.activeSelf)
            {
                if (displayRoutine != null) StopCoroutine(displayRoutine);
                displayRoutine = null;
                group.alpha = 0f;
                label.gameObject.SetActive(false);
            }
        }

        private void Awake()
        {
            GameObject canvasObject = new GameObject("HorrorTextCanvas");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvasObject.AddComponent<CanvasScaler>();
            canvasObject.AddComponent<GraphicRaycaster>();

            GameObject textObject = new GameObject("HorrorInteractionText");
            textObject.transform.SetParent(canvas.transform, false);
            label = textObject.AddComponent<TextMeshProUGUI>();
            label.font = horrorFont;
            label.fontSize = 34;
            label.color = new Color(0.82f, 0.76f, 0.76f, 1f);
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.raycastTarget = false;

            RectTransform rect = label.rectTransform;
            rect.anchorMin = new Vector2(0.12f, 0.18f);
            rect.anchorMax = new Vector2(0.88f, 0.34f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            group = textObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            textObject.SetActive(false);
        }

        public void SetFont(TMP_FontAsset font)
        {
            if (font != null && label != null) label.font = font;
        }

        public void Show(string message)
        {
            Show(message, displaySeconds);
        }

        public void Show(string message, float visibleSeconds)
        {
            if (GameFlow.IsAnyVideoPlaying) return;
            if (label == null || string.IsNullOrWhiteSpace(message)) return;
            if (displayRoutine != null) StopCoroutine(displayRoutine);
            displayRoutine = StartCoroutine(ShowRoutine(message, visibleSeconds));
        }

        public void ShowAfterCurrent(string message)
        {
            if (!string.IsNullOrWhiteSpace(message)) StartCoroutine(ShowAfterCurrentRoutine(message));
        }

        private IEnumerator ShowAfterCurrentRoutine(string message)
        {
            // Let the current interaction line finish before replacing it with the tutorial hint.
            yield return new WaitForSeconds(displaySeconds + 0.75f);
            Show(message);
        }

        private IEnumerator ShowRoutine(string message, float visibleSeconds)
        {
            label.text = message;
            label.gameObject.SetActive(true);
            group.alpha = 0f;

            const float fadeSeconds = 0.35f;
            float elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.deltaTime;
                group.alpha = Mathf.Clamp01(elapsed / fadeSeconds);
                yield return null;
            }

            group.alpha = 1f;
            yield return new WaitForSeconds(visibleSeconds);

            elapsed = 0f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.deltaTime;
                group.alpha = 1f - Mathf.Clamp01(elapsed / fadeSeconds);
                yield return null;
            }

            group.alpha = 0f;
            label.gameObject.SetActive(false);
            displayRoutine = null;
        }
    }
}
