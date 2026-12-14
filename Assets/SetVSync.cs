using UnityEngine;

public class SetVSync : MonoBehaviour
{
    void Awake()
    {
        QualitySettings.vSyncCount = 1;
        Application.targetFrameRate = -1;
    }
}