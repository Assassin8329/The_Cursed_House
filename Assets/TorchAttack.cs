using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class TorchAttack : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField, Min(0f)] float cooldown = 2f;
    [SerializeField, Min(0.1f)] float stunSeconds = 3f;
    [SerializeField, Min(0.1f)] float flashRange = 20f;
    [SerializeField, Range(1f, 180f)] float flashAngle = 100f;
    [SerializeField, Min(0.01f)] float flashDuration = 0.2f;
    [SerializeField, Min(1f)] float maximumFlashIntensity = 20f;
    [SerializeField] Light torchLight;
    [SerializeField] Camera attackCamera;

    TMP_Text prompt;
    TMP_Text stunnedMessage;
    UnityEngine.UI.Image cooldownFill;
    HintManager hints;
    float nextAttackTime = float.NegativeInfinity;
    Coroutine flashRoutine;
    Coroutine stunnedMessageRoutine;
    bool promptShown;
    bool stunnedMessageVisible;

    void Awake()
    {
        hints = FindFirstObjectByType<HintManager>();
        if (attackCamera == null) attackCamera = GetComponentInParent<Camera>();
        if (attackCamera == null) attackCamera = Camera.main;
        if (torchLight == null) torchLight = GetComponentInChildren<Light>(true);
        prompt = CreatePrompt();
        stunnedMessage = CreateStunnedMessage();
        cooldownFill = CreateCooldownBar();
    }

    void Update()
    {
        bool videoPlaying = GameFlow.IsAnyVideoPlaying;
        if (hints == null) hints = FindFirstObjectByType<HintManager>();
        int requiredClues = GameFlow.CurrentLevel == 3 ? 2 : GameFlow.CurrentLevel == 4 ? 1 : int.MaxValue;
        bool available = !videoPlaying && hints != null && hints.FoundCount >= requiredClues;
        if (prompt != null && promptShown != available)
        {
            prompt.gameObject.SetActive(available);
            promptShown = available;
        }

        if (cooldownFill != null)
        {
            float remaining = Mathf.Max(0f, nextAttackTime - Time.time);
            cooldownFill.fillAmount = cooldown <= 0f ? 1f : 1f - Mathf.Clamp01(remaining / cooldown);
            cooldownFill.transform.parent.gameObject.SetActive(available && remaining > 0f);
        }

        if (stunnedMessage != null && videoPlaying && stunnedMessageVisible)
        {
            if (stunnedMessageRoutine != null) StopCoroutine(stunnedMessageRoutine);
            stunnedMessageRoutine = null;
            stunnedMessageVisible = false;
            stunnedMessage.gameObject.SetActive(false);
        }

        bool attackPressed = Mouse.current != null
            ? Mouse.current.leftButton.wasPressedThisFrame
            : Input.GetMouseButtonDown(0);

        if (available && attackPressed && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + cooldown;
            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashAndStunExposedMonsters());
        }
    }

    IEnumerator FlashAndStunExposedMonsters()
    {
        float previousIntensity = torchLight != null ? torchLight.intensity : 0f;
        bool wasEnabled = torchLight != null && torchLight.enabled;
        if (torchLight != null)
        {
            torchLight.intensity = maximumFlashIntensity;
            torchLight.enabled = true;
        }

        int stunnedCount = StunExposedMonsters();
        if (stunnedCount > 0) ShowStunnedMessage(stunnedCount);
        yield return new WaitForSeconds(flashDuration);

        if (torchLight != null)
        {
            torchLight.intensity = previousIntensity;
            torchLight.enabled = wasEnabled;
        }
        flashRoutine = null;
    }

    int StunExposedMonsters()
    {
        if (attackCamera == null) return 0;
        int count = 0;
        var monsters = new HashSet<GameObject>();
        foreach (GrannyChaser chaser in FindObjectsByType<GrannyChaser>(FindObjectsSortMode.None))
            if (chaser != null) monsters.Add(GetMonsterRoot(chaser.transform).gameObject);
        foreach (ChaseAndKill killer in FindObjectsByType<ChaseAndKill>(FindObjectsSortMode.None))
            if (killer != null) monsters.Add(GetMonsterRoot(killer.transform).gameObject);

        foreach (GameObject monster in monsters)
        {
            if (monster == null || !IsExposed(monster.transform)) continue;
            foreach (GrannyChaser chaser in monster.GetComponentsInChildren<GrannyChaser>(true))
                chaser.Stun(stunSeconds);
            foreach (ChaseAndKill killer in monster.GetComponentsInChildren<ChaseAndKill>(true))
                killer.Stun(stunSeconds);
            StartCoroutine(DisableMonsterHitboxes(monster, stunSeconds));
            count++;
        }
        return count;
    }

    bool IsExposed(Transform monster)
    {
        Vector3 origin = attackCamera.transform.position;
        Vector3 target = monster.position + Vector3.up;
        Vector3 toMonster = target - origin;
        float distance = toMonster.magnitude;
        if (distance > flashRange || Vector3.Angle(attackCamera.transform.forward, toMonster) > flashAngle * 0.5f)
            return false;

        if (Physics.Raycast(origin, toMonster.normalized, out RaycastHit hit, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return hit.transform == monster || hit.transform.IsChildOf(monster);
        return true;
    }

    Transform GetMonsterRoot(Transform target)
    {
        for (Transform current = target; current != null; current = current.parent)
            if (current.name == "Ghost") return current;
        return target;
    }

    IEnumerator DisableMonsterHitboxes(GameObject monster, float duration)
    {
        Collider[] colliders = monster.GetComponentsInChildren<Collider>(true);
        bool[] previousStates = new bool[colliders.Length];
        for (int i = 0; i < colliders.Length; i++)
        {
            previousStates[i] = colliders[i] != null && colliders[i].enabled;
            if (colliders[i] != null) colliders[i].enabled = false;
        }
        yield return new WaitForSeconds(duration);

        for (int i = 0; i < colliders.Length; i++)
            if (colliders[i] != null) colliders[i].enabled = previousStates[i];
    }

    void ShowStunnedMessage(int count)
    {
        if (stunnedMessage == null) return;
        if (stunnedMessageRoutine != null) StopCoroutine(stunnedMessageRoutine);
        stunnedMessageRoutine = StartCoroutine(ShowStunnedMessageRoutine(count));
    }

    IEnumerator ShowStunnedMessageRoutine(int count)
    {
        stunnedMessage.text = count == 1
            ? $"Monster stunned for {stunSeconds:0.##} seconds"
            : $"{count} monsters stunned for {stunSeconds:0.##} seconds";
        stunnedMessage.gameObject.SetActive(true);
        stunnedMessageVisible = true;
        yield return new WaitForSeconds(stunSeconds);
        stunnedMessage.gameObject.SetActive(false);
        stunnedMessageVisible = false;
        stunnedMessageRoutine = null;
    }

    TMP_Text CreatePrompt()
    {
        GameObject canvasObject = new GameObject("TorchAttackPromptCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<UnityEngine.UI.CanvasScaler>();

        GameObject textObject = new GameObject("TorchAttackPrompt");
        textObject.transform.SetParent(canvasObject.transform, false);
        TMP_Text text = textObject.AddComponent<TextMeshProUGUI>();
        text.text = "Use left click to stun";
        text.fontSize = 22;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0f);
        rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 35f);
        rect.sizeDelta = new Vector2(420f, 40f);
        textObject.SetActive(false);
        return text;
    }

    TMP_Text CreateStunnedMessage()
    {
        GameObject canvasObject = new GameObject("TorchStunMessageCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<UnityEngine.UI.CanvasScaler>();

        GameObject textObject = new GameObject("TorchStunMessage");
        textObject.transform.SetParent(canvasObject.transform, false);
        TMP_Text text = textObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = 20;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(1f, 0.9f, 0.55f, 1f);

        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, -55f);
        rect.sizeDelta = new Vector2(460f, 36f);
        textObject.SetActive(false);
        return text;
    }

    UnityEngine.UI.Image CreateCooldownBar()
    {
        GameObject canvasObject = new GameObject("TorchCooldownCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasObject.AddComponent<UnityEngine.UI.CanvasScaler>();

        GameObject background = new GameObject("CooldownBackground");
        background.transform.SetParent(canvasObject.transform, false);
        UnityEngine.UI.Image backgroundImage = background.AddComponent<UnityEngine.UI.Image>();
        backgroundImage.color = new Color(0f, 0f, 0f, 0.65f);
        RectTransform backgroundRect = backgroundImage.rectTransform;
        backgroundRect.anchorMin = new Vector2(0.5f, 0f);
        backgroundRect.anchorMax = new Vector2(0.5f, 0f);
        backgroundRect.pivot = new Vector2(0.5f, 0f);
        backgroundRect.anchoredPosition = new Vector2(0f, 24f);
        backgroundRect.sizeDelta = new Vector2(130f, 8f);

        GameObject fill = new GameObject("CooldownFill");
        fill.transform.SetParent(background.transform, false);
        UnityEngine.UI.Image fillImage = fill.AddComponent<UnityEngine.UI.Image>();
        fillImage.color = new Color(1f, 0.78f, 0.25f, 1f);
        fillImage.type = UnityEngine.UI.Image.Type.Filled;
        fillImage.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)UnityEngine.UI.Image.OriginHorizontal.Left;
        RectTransform fillRect = fillImage.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        background.SetActive(false);
        return fillImage;
    }
}
