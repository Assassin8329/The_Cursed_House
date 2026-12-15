using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using System.Collections.Generic;

[RequireComponent(typeof(AudioSource))]
public class GameFlow : MonoBehaviour
{
    public static GameFlow Instance;
    public AudioClip bgmClip;

    public const int TotalLevels = 4;
    static int currentLevel = 1;

    [Header("Level Intro Videos")]
    [SerializeField] VideoClip[] levelVideos = new VideoClip[TotalLevels];

    public static int CurrentLevel => currentLevel;

    AudioSource bgm;

    void Awake()
    {
        Instance = this;
        bgm = GetComponent<AudioSource>();
        bgm.clip = bgmClip;
        bgm.loop = true;
        bgm.spatialBlend = 0f;
        bgm.volume = 0.4f;
        bgm.Play();
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SetGhostsForCurrentLevel();
        ConfigureLevelClueFrames();
        StartCoroutine(PlayLevelVideoAfterOpeningCutscene());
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
        // Frame order follows the MainScene Hierarchy order:
        // photoframe, photoframe_3, photoframe_2, photoframe_1.
        int[][] visibleFramesByLevel =
        {
            new[] { 0, 2 },
            new[] { 1, 2 },
            new[] { 0, 3 },
            new[] { 1, 3 }
        };
        string[] frameNames = { "photoframe", "photoframe_3", "photoframe_2", "photoframe_1" };
        string[][] clueTextsByLevel =
        {
            new[]
            {
                "Your next clue is on Frame 3, in the kitchen/dining area to the right of the main hall.",
                "",
                "The key is in the last bedroom upstairs. Look up; then return to the basement entrance to escape.",
                ""
            },
            new[]
            {
                "",
                "Your next clue is on Frame 3, in the kitchen/dining area to the right of the main hall.",
                "The key is in the last bedroom upstairs. Look up; then return to the basement entrance to escape.",
                ""
            },
            new[]
            {
                "Your next clue is on Frame 4. Find it to learn where the key is hidden.",
                "",
                "",
                "The key is in the last bedroom upstairs. Look up; then return to the basement entrance to escape."
            },
            new[]
            {
                "",
                "Your next clue is on Frame 4. Find it to learn where the key is hidden.",
                "",
                "The key is in the last bedroom upstairs. Look up; then return to the basement entrance to escape."
            }
        };

        // The old HintZones contained fixed-location messages. The photo frames
        // now provide the level-specific clues instead; the key stays where it is.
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
            clue.SetMessage(clueTextsByLevel[levelIndex][i]);
        }
    }

    /// <summary>Starts a new run from level one.</summary>
    public static void StartNewGame()
    {
        currentLevel = 1;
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
        player.Play();
    }

    void OnLevelVideoFinished(VideoPlayer player)
    {
        player.loopPointReached -= OnLevelVideoFinished;
        player.Stop();
        player.enabled = false;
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
        ghosts.Sort((a, b) => a.GetInstanceID().CompareTo(b.GetInstanceID()));
        int ghostsToEnable = Mathf.Clamp(currentLevel, 1, TotalLevels);

        for (int i = 0; i < ghosts.Count; i++)
            ghosts[i].SetActive(i < ghostsToEnable);

        if (ghosts.Count < ghostsToEnable)
            Debug.LogWarning($"Level {currentLevel} needs {ghostsToEnable} ghosts, but only {ghosts.Count} were found in the scene.", this);
    }

    public static void SilenceAll()
    {
        // Disabling an AudioSource stops every sound on it, including one-shots
        foreach (AudioSource s in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            s.enabled = false;
    }
}
