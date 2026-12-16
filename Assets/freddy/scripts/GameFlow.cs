using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using System.Collections.Generic;
using TMPro;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(AudioSource))]
public class GameFlow : MonoBehaviour
{
    public static GameFlow Instance;
    public AudioClip bgmClip;

    public const int TotalLevels = 4;
    static int currentLevel = 1;
    static bool torchWeaponUnlocked;

    [Header("Level Intro Videos")]
    [SerializeField] VideoClip[] levelVideos = new VideoClip[TotalLevels];

    [Header("Level 4 Basement Trigger")]
    [SerializeField] Vector3 basementTriggerSize = new Vector3(24f, 4f, 24f);

    public static int CurrentLevel => currentLevel;
    public static bool TorchWeaponUnlocked => torchWeaponUnlocked;
    public static bool IsLevelIntroPlaying { get; private set; }
    public static bool IsAnyVideoPlaying
    {
        get
        {
            if (IsLevelIntroPlaying || OpeningCutscene.IsPlayingCutscene) return true;
            foreach (VideoPlayer video in FindObjectsByType<VideoPlayer>(FindObjectsSortMode.None))
                if (video != null && video.isPlaying) return true;
            return false;
        }
    }

    AudioSource bgm;
    GameObject levelMenu;

    void Awake()
    {
        Instance = this;
        bgm = GetComponent<AudioSource>();
        bgm.clip = bgmClip;
        bgm.loop = true;
        bgm.spatialBlend = 0f;
        bgm.volume = 0.4f;
        if (bgmClip != null)
        {
            bgm.enabled = true;
            bgm.Play();
        }
        CreateLevelMenu();
    }

    void Update()
    {
        if (currentLevel == 3 && !torchWeaponUnlocked)
        {
            HintManager hints = FindFirstObjectByType<HintManager>();
            if (hints != null && hints.FoundCount >= 2)
                torchWeaponUnlocked = true;
        }

        if (Input.GetKeyDown(KeyCode.Z))
        {
            bool open = !levelMenu.activeSelf;
            levelMenu.SetActive(open);
            Time.timeScale = open ? 0f : 1f;
            Cursor.visible = open;
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        }
    }

    void CreateLevelMenu()
    {
        GameObject canvasObject = new GameObject("ZLevelSelectCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 250;
        canvasObject.AddComponent<CanvasScaler>();
        canvasObject.AddComponent<GraphicRaycaster>();

        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject eventSystem = new GameObject("LevelMenuEventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }

        levelMenu = new GameObject("LevelSelectPanel");
        levelMenu.transform.SetParent(canvas.transform, false);
        Image panel = levelMenu.AddComponent<Image>();
        panel.color = new Color(0.025f, 0.015f, 0.02f, 0.94f);
        RectTransform panelRect = levelMenu.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(440f, 540f);
        panelRect.anchoredPosition = Vector2.zero;

        AddMenuLabel(levelMenu.transform, "SELECT A LEVEL", 34, new Vector2(0f, 205f), new Vector2(400f, 55f));
        for (int i = 1; i <= TotalLevels; i++)
        {
            int selectedLevel = i;
            AddMenuButton(levelMenu.transform, $"LEVEL {i}", new Vector2(0f, 125f - (i - 1) * 75f), () => StartLevel(selectedLevel));
        }
        AddMenuButton(levelMenu.transform, "END GAME", new Vector2(0f, -205f), EndGame);
        levelMenu.SetActive(false);
    }

    void AddMenuLabel(Transform parent, string text, float size, Vector2 position, Vector2 dimensions)
    {
        GameObject obj = new GameObject("MenuTitle");
        obj.transform.SetParent(parent, false);
        TextMeshProUGUI label = obj.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.9f, 0.82f, 0.8f);
        RectTransform rect = label.rectTransform;
        rect.sizeDelta = dimensions;
        rect.anchoredPosition = position;
    }

    void AddMenuButton(Transform parent, string text, Vector2 position, UnityEngine.Events.UnityAction action)
    {
        GameObject obj = new GameObject(text);
        obj.transform.SetParent(parent, false);
        Image image = obj.AddComponent<Image>();
        image.color = new Color(0.22f, 0.035f, 0.045f, 1f);
        Button button = obj.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(300f, 54f);
        rect.anchoredPosition = position;

        GameObject labelObject = new GameObject("Label");
        labelObject.transform.SetParent(obj.transform, false);
        TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = 24;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
    }

    void StartLevel(int level)
    {
        currentLevel = Mathf.Clamp(level, 1, TotalLevels);
        IsLevelIntroPlaying = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void EndGame()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SetGhostsForCurrentLevel();
        ConfigureKeyLocation();
        ConfigureLevelClueFrames();
        StartCoroutine(PlayLevelVideoAfterOpeningCutscene());
    }

    void ConfigureKeyLocation()
    {
        GameObject key = GameObject.Find("Key");
        if (key == null)
        {
            Debug.LogWarning("GameFlow: Key object was not found; keeping its scene position.", this);
            return;
        }

        Vector3[] positions =
        {
            new Vector3(-9.444f, 1.393f, -21.354f), // upstairs bedroom
            new Vector3(-18.488f, 1.621f, -10.148f), // far upstairs picture room
            new Vector3(6.936f, 1.56f, -24.989f), // kitchen/dining picture room
            new Vector3(-16.519f, 1.4f, -7.632f) // Room 4
        };

        key.transform.position = positions[Mathf.Clamp(currentLevel, 1, TotalLevels) - 1];
    }

    System.Collections.IEnumerator PlayLevelVideoAfterOpeningCutscene()
    {
        // Let OpeningCutscene.Start run before deciding whether the opening clip is active.
        yield return null;
        while (OpeningCutscene.IsPlayingCutscene)
            yield return null;

        PlayCurrentLevelVideo();
    }

    void ConfigureLevelClueFrames()
    {
        HintManager hintManager = FindFirstObjectByType<HintManager>();
        if (hintManager != null) hintManager.totalHints = CurrentLevel == 4 ? 4 : 2;

        // Frame order follows the four clue locations shown in the MainScene Hierarchy.
        int[][] visibleFramesByLevel =
        {
            new[] { 0, 2 },
            new[] { 1, 2 },
            new[] { 0, 3 },
            new[] { 0, 1, 2, 3 }
        };
        string[] frameNames =
        {
            "photoframe",
            "photoframe_3",
            "photoframe_2",
            "photoframe_1"
        };
        string[] frameLocations =
        {
            "the main bedroom near the cupboard",
            "the living room beside the ground-floor stairs",
            "beside the stairs to the first floor",
            "the first-floor bedroom"
        };
        const string keyMessage = "You found both clues. The key is in the dining area near the cabinet. Take it, then return to the basement entrance in the starting hallway.";
        string[] levelFourRiddles =
        {
            "Four secrets hide in frames. Find the next where the living room meets the stairs.",
            "I climb without feet. Seek the frame beside the stairs that lead up.",
            "Your next secret waits where dreams are kept, in the first-floor bedroom.",
            "All four clues are found. The key waits by the dining-room cabinet; then return to the basement entrance."
        };

        // The old HintZones contained fixed-location messages. Photo frames now
        // provide the level-specific clues, including the key's current location.
        foreach (HintZone oldHint in FindObjectsByType<HintZone>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            oldHint.gameObject.SetActive(false);

        var frames = new Dictionary<string, GameObject>();
        foreach (Transform item in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (System.Array.IndexOf(frameNames, item.name) >= 0)
                frames[item.name] = item.gameObject;
        }

        int levelIndex = Mathf.Clamp(CurrentLevel, 1, TotalLevels) - 1;
        var visible = new HashSet<int>(visibleFramesByLevel[levelIndex]);
        int[] cluePair = visibleFramesByLevel[levelIndex];
        ClueFrameTrigger.BeginLevel(CurrentLevel);

        for (int i = 0; i < frameNames.Length; i++)
        {
            if (!frames.TryGetValue(frameNames[i], out GameObject frame))
            {
                Debug.LogWarning($"GameFlow: clue frame '{frameNames[i]}' was not found in the scene.", this);
                continue;
            }

            bool showFrame = visible.Contains(i);
            frame.SetActive(showFrame);

            ClueFrameTrigger clue = frame.GetComponent<ClueFrameTrigger>();
            if (clue == null) clue = frame.AddComponent<ClueFrameTrigger>();
            clue.enabled = showFrame;
            SphereCollider trigger = frame.GetComponent<SphereCollider>();
            if (trigger != null) trigger.enabled = showFrame;

            if (showFrame)
            {
                if (CurrentLevel == 4)
                {
                    clue.SetRiddle(CurrentLevel, i, levelFourRiddles[i]);
                }
                else
                {
                    int otherFrame = cluePair[0] == i ? cluePair[1] : cluePair[0];
                    string firstMessage = $"Your other clue is {frameLocations[otherFrame]}. Look there next.";
                    clue.SetSequence(CurrentLevel, i, firstMessage, keyMessage);
                }
            }
        }
    }

    /// <summary>Starts a new run from level one.</summary>
    public static void StartNewGame()
    {
        currentLevel = 1;
        torchWeaponUnlocked = false;
        IsLevelIntroPlaying = false;
        Time.timeScale = 1f;
        OpeningCutscene.ResetForNewRun();
    }

    /// <summary>
    /// Advances after a successful escape. Returns false after the last level.
    /// </summary>
    public static bool AdvanceLevel()
    {
        if (currentLevel >= TotalLevels) return false;

        currentLevel++;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        return true;
    }

    void PlayCurrentLevelVideo()
    {
        WinSequence winSequence = FindFirstObjectByType<WinSequence>();
        VideoPlayer player = winSequence != null ? winSequence.winVideo : null;

        if (player == null)
        {
            Debug.LogWarning("GameFlow: no VideoPlayer is assigned to WinSequence; starting gameplay without the level intro.", this);
            return;
        }

        if (levelVideos == null || levelVideos.Length < TotalLevels || levelVideos[currentLevel - 1] == null)
        {
            Debug.LogWarning($"GameFlow: assign the Level 1–{TotalLevels} VideoClips in the GameFlow Inspector; starting gameplay without the intro.", this);
            return;
        }

        player.Stop();
        player.enabled = true;
        player.clip = levelVideos[currentLevel - 1];
        player.isLooping = false;
        player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        player.loopPointReached -= OnLevelVideoFinished;
        player.loopPointReached += OnLevelVideoFinished;

        Time.timeScale = 0f;
        IsLevelIntroPlaying = true;
        player.Play();
    }

    void OnLevelVideoFinished(VideoPlayer player)
    {
        player.loopPointReached -= OnLevelVideoFinished;
        player.Stop();
        player.enabled = false;
        IsLevelIntroPlaying = false;
        Time.timeScale = 1f;
    }

    void SetGhostsForCurrentLevel()
    {
        // Include disabled ghosts so each level can turn on the required number.
        var ghostObjects = new HashSet<GameObject>();
        foreach (ChaseAndKill ghost in FindObjectsByType<ChaseAndKill>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            ghostObjects.Add(ghost.gameObject);
        foreach (GrannyChaser ghost in FindObjectsByType<GrannyChaser>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            ghostObjects.Add(ghost.gameObject);

        var ghosts = new List<GameObject>(ghostObjects);
        foreach (GameObject ghost in ghosts)
        {
            ghost.SetActive(false);
        }

        // Level 4 uses four house ghosts and both basement ghosts. Earlier
        // levels keep their existing progression of one ghost per level.
        int ghostsToEnable = currentLevel == TotalLevels ? 6 : Mathf.Clamp(currentLevel, 1, TotalLevels);
        var requiredGhosts = new HashSet<GameObject>();
        if (currentLevel == TotalLevels)
        {
            foreach (GameObject ghost in ghosts)
            {
                if (ghost.name == "ground ghost" || ghost.name == "ground ghost2")
                    requiredGhosts.Add(ghost);
            }

            if (requiredGhosts.Count < 2)
                Debug.LogWarning("Level 4 expects both 'ground ghost' and 'ground ghost2' in the scene.", this);
        }

        var optionalGhosts = new List<GameObject>();
        foreach (GameObject ghost in ghosts)
            if (!requiredGhosts.Contains(ghost)) optionalGhosts.Add(ghost);
        Shuffle(optionalGhosts);

        var enabledGhosts = new HashSet<GameObject>(requiredGhosts);
        for (int i = 0; enabledGhosts.Count < ghostsToEnable && i < optionalGhosts.Count; i++)
            enabledGhosts.Add(optionalGhosts[i]);

        var basementChasers = new List<GrannyChaser>();
        foreach (GameObject ghost in requiredGhosts)
        {
            GrannyChaser chaser = ghost.GetComponent<GrannyChaser>();
            if (chaser != null)
            {
                chaser.SetDormant(true);
                basementChasers.Add(chaser);
            }
        }

        for (int i = 0; i < ghosts.Count; i++)
        {
            ghosts[i].SetActive(enabledGhosts.Contains(ghosts[i]));
        }

        if (currentLevel == TotalLevels && basementChasers.Count > 0)
            CreateBasementGhostWakeTrigger(basementChasers);

        if (ghosts.Count < ghostsToEnable)
            Debug.LogWarning($"Level {currentLevel} needs {ghostsToEnable} ghosts, but only {ghosts.Count} were found in the scene.", this);
    }

    void CreateBasementGhostWakeTrigger(List<GrannyChaser> basementChasers)
    {
        Vector3 center = Vector3.zero;
        foreach (GrannyChaser ghost in basementChasers)
            center += ghost.transform.position;
        center /= basementChasers.Count;
        center.y -= 0.25f;

        GameObject triggerObject = new GameObject("Level 4 Basement Ghost Trigger");
        triggerObject.transform.position = center;
        BoxCollider triggerCollider = triggerObject.AddComponent<BoxCollider>();
        triggerCollider.isTrigger = true;
        triggerCollider.size = basementTriggerSize;

        BasementGhostWakeTrigger wakeTrigger = triggerObject.AddComponent<BasementGhostWakeTrigger>();
        wakeTrigger.Initialize(basementChasers.ToArray());
    }

    static void Shuffle<T>(List<T> items)
    {
        for (int i = items.Count - 1; i > 0; i--)
        {
            int randomIndex = Random.Range(0, i + 1);
            T temporary = items[i];
            items[i] = items[randomIndex];
            items[randomIndex] = temporary;
        }
    }

    public static void SilenceAll()
    {
        // Disabling an AudioSource stops every sound on it, including one-shots
        foreach (AudioSource s in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            s.enabled = false;
    }
}
