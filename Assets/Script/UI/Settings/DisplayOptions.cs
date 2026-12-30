using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>桌面和 Android 共用的画面选项，场景切换后重新绑定相机和特效。</summary>
public static class DisplayOptions
{
    public static readonly int[] Rates = { 30, 60, 90, 120, 144, -1 };
    public static readonly string[] Presets = { "default", "smooth", "max" };
    public static readonly string[] Modes = { "fullscreen", "windowed", "borderless" };
    public static int Rate { get; private set; }
    public static int Quality { get; private set; }
    public static int Window { get; private set; }
    public static bool Mobile
    {
        get
        {
#if UNITY_ANDROID || UNITY_IOS
            return true;
#else
            return Application.isMobilePlatform;
#endif
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;
        Rate = Array.IndexOf(Rates, PlayerPrefs.GetInt("Display.Fps", 60));
        if (Rate < 0) Rate = 1;
        Quality = Mathf.Clamp(PlayerPrefs.GetInt("Display.Quality", 0), 0, 2);
        int fallback = PlayerPrefs.HasKey("IsFullScreen") ? (PlayerPrefs.GetInt("IsFullScreen") == 1 ? 2 : 1) :
            Screen.fullScreenMode == FullScreenMode.Windowed ? 1 : Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen ? 0 : 2;
        Window = Mathf.Clamp(PlayerPrefs.GetInt("Display.Window", fallback), 0, 2);
        ApplyQuality();
        if (PlayerPrefs.HasKey("Display.Window") || PlayerPrefs.HasKey("IsFullScreen")) ApplyWindow();
    }

    public static void Select(int row, int value)
    {
        if (row == 0)
        {
            Rate = (value + Rates.Length) % Rates.Length;
            ApplyRate();
            PlayerPrefs.SetInt("Display.Fps", Rates[Rate]);
        }
        else if (row == 1)
        {
            Quality = (value + Presets.Length) % Presets.Length;
            ApplyQuality();
            ApplyScene();
            PlayerPrefs.SetInt("Display.Quality", Quality);
        }
        else if (row == 2 && !Mobile)
        {
            Window = (value + Modes.Length) % Modes.Length;
            ApplyWindow();
            PlayerPrefs.SetInt("Display.Window", Window);
        }
        PlayerPrefs.Save();
    }

    private static void ApplyRate()
    {
        QualitySettings.vSyncCount = 0;
        int fps = Rates[Rate];
        // Android 上 -1 会变成 30 帧，改用面板原生刷新率。
        if (Mobile)
        {
            int native = Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);
            if (native <= 0) native = 60;
            fps = fps < 0 ? native : Mathf.Min(native, fps);
        }
        Application.targetFrameRate = fps;
    }

    private static void ApplyWindow()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // 由 Windows 与 Unity 保留上次窗口大小，拖动边缘时只更新视口。
        var mode = Window == 0 ? FullScreenMode.ExclusiveFullScreen :
            Window == 1 ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
        if (Screen.fullScreenMode != mode) Screen.fullScreenMode = mode;
#endif
    }

    private static void ApplyQuality()
    {
        int index = Quality == 1 ? 0 : Quality == 2 ? QualitySettings.names.Length - 1 : (Mobile ? 2 : 3);
        QualitySettings.SetQualityLevel(Mathf.Min(index, QualitySettings.names.Length - 1), true);
        QualitySettings.shadows = Quality == 1 ? ShadowQuality.Disable :
            Quality == 2 ? ShadowQuality.All : ShadowQuality.HardOnly;
        QualitySettings.particleRaycastBudget = Quality == 1 ? 16 : Quality == 2 ? 1024 : 256;
        ApplyRate();
    }

    private static void OnScene(Scene scene, LoadSceneMode mode) => ApplyScene();

    private static void ApplyScene()
    {
        var camera = Camera.main;
        if (!camera) return;
        var visuals = camera.GetComponent<SceneQuality>();
        if (!visuals) visuals = camera.gameObject.AddComponent<SceneQuality>();
        visuals.Apply(Quality);
    }
}
