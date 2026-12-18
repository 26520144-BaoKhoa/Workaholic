using UnityEngine;

/// <summary>
/// Ép cửa sổ game luôn có tỉ lệ 9:16 (dọc) khi chạy bản build.
/// Script này TỰ CHẠY khi mở game: không cần gắn vào GameObject nào.
/// Trong Unity Editor thì không làm gì (Game view đã được chỉnh 9:16 sẵn).
/// </summary>
public static class PortraitWindow
{
    const float WindowHeightRatio = 0.85f; // chiều cao cửa sổ = 85% chiều cao màn hình (chừa chỗ cho thanh tiêu đề, taskbar)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
#if !UNITY_EDITOR
        int height = Mathf.RoundToInt(Screen.currentResolution.height * WindowHeightRatio);
        int width = Mathf.RoundToInt(height * 9f / 16f);
        Screen.SetResolution(width, height, FullScreenMode.Windowed);
#endif
    }
}
