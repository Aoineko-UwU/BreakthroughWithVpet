using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 显示选项
/// - 按平台保存和应用帧率、画质与窗口模式
/// </summary>
public static class DisplayOptions
{
    #region 配置与运行状态

    /// <summary>帧率选项，负一表示不设固定上限</summary>
    public static readonly int[] Rates = { 30, 60, 90, 120, 144, -1 };
    /// <summary>画质名称在文案表中的键</summary>
    public static readonly string[] Presets = { "default", "smooth", "max" };
    /// <summary>窗口模式在文案表中的键</summary>
    public static readonly string[] Modes = { "fullscreen", "windowed", "borderless" };
    /// <summary>当前帧率选项的下标</summary>
    public static int Rate { get; private set; }
    /// <summary>当前画质预设的下标</summary>
    public static int Quality { get; private set; }
    /// <summary>当前窗口模式的下标</summary>
    public static int Window { get; private set; }
    /// <summary>是否使用移动端布局与显示策略</summary>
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

    #endregion

    #region 偏好读取与选项切换

    /// <summary>启动时读取偏好并注册场景加载事件</summary>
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

    /// <summary>循环选择对应行的选项并应用更改</summary>
    /// <param name="row">设置行号，依次对应帧率、画质和窗口</param>
    /// <param name="value">目标选项的下标</param>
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

    #endregion

    #region 应用显示配置

    /// <summary>按平台限制设置目标帧率</summary>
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

    /// <summary>应用桌面窗口模式</summary>
    private static void ApplyWindow()
    {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // 由 Windows 与 Unity 保留上次窗口大小，拖动边缘时只更新视口。
        var mode = Window == 0 ? FullScreenMode.ExclusiveFullScreen :
            Window == 1 ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
        if (Screen.fullScreenMode != mode) Screen.fullScreenMode = mode;
#endif
    }

    /// <summary>按画质预设设置渲染参数</summary>
    private static void ApplyQuality()
    {
        int index = Quality == 1 ? 0 : Quality == 2 ? QualitySettings.names.Length - 1 : (Mobile ? 2 : 3);
        QualitySettings.SetQualityLevel(Mathf.Min(index, QualitySettings.names.Length - 1), true);
        QualitySettings.shadows = Quality == 1 ? ShadowQuality.Disable :
            Quality == 2 ? ShadowQuality.All : ShadowQuality.HardOnly;
        QualitySettings.particleRaycastBudget = Quality == 1 ? 16 : Quality == 2 ? 1024 : 256;
        ApplyRate();
    }

    /// <summary>场景加载完成后重新应用画质</summary>
    /// <param name="scene">刚加载完成的场景</param>
    /// <param name="mode">本次场景加载方式</param>
    private static void OnScene(Scene scene, LoadSceneMode mode) => ApplyScene();

    /// <summary>为当前场景应用相机和环境效果</summary>
    private static void ApplyScene()
    {
        var camera = Camera.main;
        if (!camera) return;
        var visuals = camera.GetComponent<SceneQuality>();
        if (!visuals) visuals = camera.gameObject.AddComponent<SceneQuality>();
        visuals.Apply(Quality);
    }

    #endregion
}
