using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class GameFlow : MonoBehaviour
{
    public static GameFlow Instance;
    public AudioClip bgmClip;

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

    public static void SilenceAll()
    {
        // Disabling an AudioSource stops every sound on it, including one-shots
        foreach (AudioSource s in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            s.enabled = false;
    }
}