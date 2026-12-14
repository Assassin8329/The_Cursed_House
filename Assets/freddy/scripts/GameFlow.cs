using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

[RequireComponent(typeof(AudioSource))]
public class GameFlow : MonoBehaviour
{
    public static GameFlow Instance;
    public AudioClip bgmClip;

    const int TotalLevels = 4;
    static int currentLevel = 1;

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
        SetGhostsForCurrentLevel();
    }

    /// <summary>Starts a new run from level one.</summary>
    public static void StartNewGame()
    {
        currentLevel = 1;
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
