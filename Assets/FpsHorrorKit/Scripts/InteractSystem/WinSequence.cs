using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

public class WinSequence : MonoBehaviour
{
    public VideoPlayer winVideo;
    public int menuSceneIndex = 0;

    void Awake()
    {
        if (!winVideo) winVideo = GetComponent<VideoPlayer>();
    }

    public void Play()
    {
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (winVideo != null)
        {
            winVideo.Prepare();
            while (!winVideo.isPrepared) yield return null;

            winVideo.Play();
            yield return null;
            while (winVideo.isPlaying) yield return null;
        }

        if (!GameFlow.AdvanceLevel())
            SceneManager.LoadScene(menuSceneIndex);
    }
}
