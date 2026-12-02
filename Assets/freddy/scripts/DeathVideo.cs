using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

[RequireComponent(typeof(VideoPlayer))]
public class DeathVideo : MonoBehaviour
{
    VideoPlayer vp;

    void Awake()
    {
        vp = GetComponent<VideoPlayer>();
        vp.playOnAwake = false;
        vp.loopPointReached += OnEnd;
    }

    public void Play()
    {
        vp.Play();
    }

    void OnEnd(VideoPlayer source)
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}