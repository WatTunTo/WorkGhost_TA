using UnityEngine;

public class BenchmarkSetup : MonoBehaviour
{
    void Awake()
    {
        // 1) ตั้ง Quality Level ก่อน (เพราะจะรีเซ็ตค่าหลายอย่าง)
        QualitySettings.SetQualityLevel(2, true); // ใส่ index ที่กลุ่มเลือกจริง

        // 2) แล้วค่อยปิด VSync และปลดเพดานเฟรมเรต
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;

        // 3) ล็อกความละเอียด
        Screen.SetResolution(1920, 1080, FullScreenMode.FullScreenWindow);

        // 4) เช็กค่าจริงใน Player.log / Development Build console
        Debug.Log($"[Benchmark] Quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} " +
                  $"vSync={QualitySettings.vSyncCount} targetFPS={Application.targetFrameRate} " +
                  $"res={Screen.width}x{Screen.height}");
    }
}