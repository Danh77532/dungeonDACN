using UnityEngine;

// Khoa VSync va FPS on dinh de demo muot tren laptop va may chieu
public class FrameRateSetup : MonoBehaviour
{
    [Header("Cau hinh khung hinh")]
    [SerializeField] bool enableVSync = true;
    [SerializeField] int targetFrameRate = 60;

    void Awake()
    {
        QualitySettings.vSyncCount = enableVSync ? 1 : 0;
        Application.targetFrameRate = targetFrameRate;
    }
}
