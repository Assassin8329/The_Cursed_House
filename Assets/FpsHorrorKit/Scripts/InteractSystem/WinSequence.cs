using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class WinSequence : MonoBehaviour
{
    public VideoPlayer winVideo;
    [SerializeField] VideoClip thankYouVideo;
    public int menuSceneIndex = 0;

    void Awake()
    {
        if (!winVideo) winVideo = GetComponent<VideoPlayer>();
        if (thankYouVideo == null && winVideo != null) thankYouVideo = winVideo.clip;
    }

    public void Play()
    {
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // Levels 1–3 move straight to the next level. Its intro plays on scene start.
        if (GameFlow.CurrentLevel < GameFlow.TotalLevels)
        {
            GameFlow.AdvanceLevel();
            yield break;
        }

        if (winVideo != null)
        {
            winVideo.enabled = true;
            winVideo.Stop();
            winVideo.clip = thankYouVideo;
            winVideo.isLooping = false;
            winVideo.Prepare();
            while (!winVideo.isPrepared) yield return null;

            winVideo.Play();
            yield return null;
            while (winVideo.isPlaying) yield return null;
        }

        SceneManager.LoadScene(menuSceneIndex);
    }
}
