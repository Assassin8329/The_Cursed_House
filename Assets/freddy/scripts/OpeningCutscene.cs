using UnityEngine;
using UnityEngine.Video;

/// <summary>Plays the opening cutscene once per run, then lets gameplay continue.</summary>
[RequireComponent(typeof(VideoPlayer))]
public class OpeningCutscene : MonoBehaviour
{
    [SerializeField] private VideoPlayer videoPlayer;

    private static bool hasPlayedThisRun;
    public static bool IsPlayingCutscene { get; private set; }
    private bool isPlaying;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStaticsForPlaySession()
    {
        hasPlayedThisRun = false;
    }

    void Awake()
    {
        if (videoPlayer == null) videoPlayer = GetComponent<VideoPlayer>();
        if (videoPlayer == null)
        {
            Debug.LogError("OpeningCutscene: no VideoPlayer is assigned or attached.", this);
            enabled = false;
            return;
        }

        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        videoPlayer.audioOutputMode = VideoAudioOutputMode.Direct;
        videoPlayer.errorReceived += OnVideoError;
        videoPlayer.prepareCompleted += OnVideoPrepared;
        videoPlayer.loopPointReached += OnVideoFinished;
        Debug.Log($"OpeningCutscene: initialized. Clip={(videoPlayer.clip != null ? videoPlayer.clip.name : "<none>")}, active={gameObject.activeInHierarchy}, camera={videoPlayer.targetCamera}.", this);
    }

    void Start()
    {
        if (hasPlayedThisRun)
        {
            Debug.Log("OpeningCutscene: skipped because it already played this run.", this);
            return;
        }

        if (videoPlayer.clip == null)
        {
            Debug.LogError("OpeningCutscene: Video Player has no Video Clip assigned; cutscene cannot start.", this);
            return;
        }

        hasPlayedThisRun = true;
        isPlaying = true;
        IsPlayingCutscene = true;
        Time.timeScale = 0f;
        Debug.Log($"OpeningCutscene: preparing '{videoPlayer.clip.name}' ({videoPlayer.clip.length:F1}s).", this);
        videoPlayer.Prepare();
    }

    void OnVideoPrepared(VideoPlayer source)
    {
        if (!isPlaying) return;
        Debug.Log($"OpeningCutscene: prepared; starting playback. isPrepared={source.isPrepared}, frame={source.frameCount}.", this);
        for (ushort track = 0; track < source.audioTrackCount; track++)
        {
            source.EnableAudioTrack(track, true);
            source.SetDirectAudioMute(track, false);
            source.SetDirectAudioVolume(track, 1f);
        }
        source.Play();
    }

    void OnVideoError(VideoPlayer source, string message)
    {
        Debug.LogError($"OpeningCutscene: Video Player error: {message}", this);
        ResumeGameplay();
    }

    void Update()
    {
        if (isPlaying && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            Skip();
    }

    void OnGUI()
    {
        if (!isPlaying) return;

        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.LowerCenter,
            fontSize = Mathf.Max(18, Screen.height / 32),
            fontStyle = FontStyle.Bold
        };
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(0, Screen.height - 70, Screen.width, 48), "Press Enter to skip", style);
    }

    void Skip()
    {
        if (!isPlaying) return;
        Debug.Log("OpeningCutscene: skipped by Enter; resuming gameplay.", this);
        videoPlayer.Stop();
        ResumeGameplay();
    }

    void OnVideoFinished(VideoPlayer source)
    {
        if (!isPlaying) return;
        Debug.Log("OpeningCutscene: playback finished; resuming gameplay.", this);
        ResumeGameplay();
    }

    void ResumeGameplay()
    {
        if (!isPlaying) return;
        isPlaying = false;
        IsPlayingCutscene = false;
        Time.timeScale = 1f;
    }

    void OnDestroy()
    {
        if (videoPlayer != null)
        {
            videoPlayer.errorReceived -= OnVideoError;
            videoPlayer.prepareCompleted -= OnVideoPrepared;
            videoPlayer.loopPointReached -= OnVideoFinished;
        }
        if (isPlaying) Time.timeScale = 1f;
        if (isPlaying) IsPlayingCutscene = false;
    }

    public static void ResetForNewRun()
    {
        hasPlayedThisRun = false;
    }
}
