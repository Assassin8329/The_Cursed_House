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
        PlayCurrentLevelVideo();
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
