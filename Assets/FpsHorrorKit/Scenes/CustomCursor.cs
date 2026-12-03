using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class CustomCursor : MonoBehaviour
{
    public static CustomCursor Instance;

    [Header("Cursor Image")]
    public Texture2D handCursor;

    [Header("Cursor Size")]
    public Vector2 cursorSize = new Vector2(128, 128);

    [Header("Hotspot")]
    public Vector2 hotspot = new Vector2(20, 20);

    private Canvas cursorCanvas;
    private RawImage cursorImage;
    private RectTransform cursorRect;

    private bool menuCursorVisible = false;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        CreateCursor();

        SceneManager.sceneLoaded += OnSceneLoaded;

        ApplySceneCursor(SceneManager.GetActiveScene().name);
    }

    void CreateCursor()
    {
        GameObject canvasObject = new GameObject("CustomCursorCanvas");

        canvasObject.transform.SetParent(transform);

        cursorCanvas = canvasObject.AddComponent<Canvas>();
        cursorCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        cursorCanvas.sortingOrder = 9999;

        cursorCanvas.pixelPerfect = true;

        GameObject imageObject = new GameObject("HandCursor");

        imageObject.transform.SetParent(canvasObject.transform, false);

        cursorImage = imageObject.AddComponent<RawImage>();
        cursorImage.texture = handCursor;
        cursorImage.raycastTarget = false;

        cursorRect = imageObject.GetComponent<RectTransform>();

        cursorRect.sizeDelta = cursorSize;
        cursorRect.anchorMin = Vector2.zero;
        cursorRect.anchorMax = Vector2.zero;
        cursorRect.pivot = Vector2.zero;

        cursorCanvas.gameObject.SetActive(false);
    }

    void Update()
    {
        if (menuCursorVisible && cursorRect != null)
        {
            cursorRect.position =
                (Vector2)Input.mousePosition - hotspot;
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplySceneCursor(scene.name);
    }

    void ApplySceneCursor(string sceneName)
    {
        if (sceneName == "MainMenu")
            ShowMenuCursor();
        else
            HideGameCursor();
    }

    public void ShowMenuCursor()
    {
        if (handCursor == null)
        {
            Debug.LogError("Assign your hand cursor PNG!");
            return;
        }

        cursorImage.texture = handCursor;

        menuCursorVisible = true;
        cursorCanvas.gameObject.SetActive(true);

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.None;
    }

    public void HideGameCursor()
    {
        menuCursorVisible = false;

        if (cursorCanvas != null)
            cursorCanvas.gameObject.SetActive(false);

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }
}