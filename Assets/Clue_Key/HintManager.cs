using System.Collections;
using System.Collections.Generic;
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
    string keyRoomName;

    public bool AllHintsFound => found >= totalHints;
    public int FoundCount => found;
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
        TryRandomizeClueAndKeyLocations();
        found = 1;
        Show("Find the key. You have two minutes.");
    }

    void TryRandomizeClueAndKeyLocations()
    {
        HintZone[] clueZones = FindObjectsByType<HintZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        KeyZone[] keyZones = FindObjectsByType<KeyZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        ClueKeySpawnPoint[] allPoints = FindObjectsByType<ClueKeySpawnPoint>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        if (clueZones.Length == 0 || keyZones.Length == 0) return;

        var cluePoints = new List<ClueKeySpawnPoint>();
        var keyPoints = new List<ClueKeySpawnPoint>();
        foreach (ClueKeySpawnPoint point in allPoints)
        {
            if (point.canSpawnClue) cluePoints.Add(point);
            if (point.canSpawnKey) keyPoints.Add(point);
        }

        if (cluePoints.Count < clueZones.Length || keyPoints.Count < 2)
        {
            Debug.LogWarning("Add at least one clue spawn point per clue and two key spawn points. Leaving the authored clue and key positions unchanged.", this);
            return;
        }

        cluePoints.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        keyPoints.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        clueZones = SortCluesByName(clueZones);

        var selectedCluePoints = new List<ClueKeySpawnPoint>();
        var randomCluePoints = new List<ClueKeySpawnPoint>();
        foreach (ClueKeySpawnPoint point in cluePoints)
        {
            if (point.keepClueHere) selectedCluePoints.Add(point);
            else randomCluePoints.Add(point);
        }

        if (selectedCluePoints.Count > clueZones.Length)
        {
            Debug.LogWarning("There are more fixed clue spawn points than clue objects. Check the Keep Clue Here settings.", this);
            return;
        }

        Shuffle(randomCluePoints);
        for (int i = 0; selectedCluePoints.Count < clueZones.Length; i++)
            selectedCluePoints.Add(randomCluePoints[i]);

        var availableKeyPoints = new List<ClueKeySpawnPoint>();
        foreach (ClueKeySpawnPoint point in keyPoints)
        {
            bool overlapsCluePoint = selectedCluePoints.Contains(point);
            if (!overlapsCluePoint) availableKeyPoints.Add(point);
        }

        if (availableKeyPoints.Count == 0)
        {
            Debug.LogWarning("Key spawn points overlap all selected clue points. Add separate key spawn points.", this);
            return;
        }

        Shuffle(selectedCluePoints);
        Shuffle(availableKeyPoints);

        for (int i = 0; i < clueZones.Length; i++)
        {
            ClueKeySpawnPoint point = selectedCluePoints[i];
            clueZones[i].transform.position = point.transform.position;
            clueZones[i].message = string.IsNullOrWhiteSpace(point.clueMessage)
                ? $"You found a clue in the {point.roomName}. Keep searching for the other clues."
                : point.clueMessage;
        }

        ClueKeySpawnPoint keyPoint = availableKeyPoints[Random.Range(0, availableKeyPoints.Count)];
        foreach (KeyZone key in keyZones)
        {
            key.MoveTo(keyPoint.transform.position);
        }

        keyRoomName = keyPoint.roomName;
    }

    static HintZone[] SortCluesByName(HintZone[] clues)
    {
        System.Array.Sort(clues, (a, b) => string.CompareOrdinal(a.name, b.name));
        return clues;
    }

    static void Shuffle<T>(List<T> items)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int swapIndex = Random.Range(0, i + 1);
            (items[i], items[swapIndex]) = (items[swapIndex], items[i]);
        }
    }

    public void ShowZoneHint(string message)
    {
        found++;
        if (AllHintsFound && !string.IsNullOrWhiteSpace(keyRoomName))
            Show($"The key is hidden in the {keyRoomName}. Take it back to the basement entrance in the starting hallway.");
        else
            Show(message);
    }

    public void Show(string message)
    {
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
