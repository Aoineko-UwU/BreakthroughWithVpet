using System;
using UnityEngine;

/// <summary>
/// 地图时段
/// - 区分正午、黄昏和午夜的环境预设
/// </summary>
public enum MapTimeOfDay
{
    /// <summary>正午光照</summary>
    Noon,
    /// <summary>黄昏光照</summary>
    Sunset,
    /// <summary>午夜光照</summary>
    Midnight
}

/// <summary>
/// 地图光照状态
/// - 保存场景当前的光照参数以便插值
/// </summary>
public struct MapLightState
{
    /// <summary>目标时段</summary>
    public MapTimeOfDay TimeOfDay { get; }

    /// <summary>URP 2D 全局光颜色</summary>
    public Color Color { get; }

    /// <summary>URP 2D 全局光强度</summary>
    public float Intensity { get; }

    /// <summary>保存一个时段的实际光照状态</summary>
    /// <param name="timeOfDay">目标时段</param>
    /// <param name="color">当前光照颜色</param>
    /// <param name="intensity">当前光照强度</param>
    public MapLightState(MapTimeOfDay timeOfDay, Color color, float intensity)
    {
        TimeOfDay = timeOfDay;
        Color = color;
        Intensity = intensity;
    }
}

/// <summary>
/// 地图管理器
/// - 负责场景地图生成、环境粒子开关、跟随目标及统一时段光照调度
/// </summary>
[DisallowMultipleComponent]
public sealed class MapManager : Singleton<MapManager>
{
    #region 地图与光照配置

    /// <summary>
    /// 时段光照预设
    /// - 为指定时段提供灯光参数
    /// </summary>
    [Serializable]
    public struct LightPreset
    {
        [Tooltip("照亮使用 2D Lit 材质的精灵、角色和 Tilemap 的光颜色")]
        public Color color;

        [Tooltip("全局 2D 光强度"), Min(0f)]
        public float intensity;
    }

    [Tooltip("本场景允许生成的地图预制体，独立营地主菜单不读取此列表")]
    [SerializeField] private MapEnvironment[] mapPrefabs;

    [Tooltip("绘制地图的正交相机")]
    [SerializeField] private Camera mapCamera;

    [Tooltip("背景和环境粒子的跟随目标；留空时跟随地图相机")]
    [SerializeField] private Transform focusTarget;

    [Tooltip("是否生成当前地图配置的环境粒子")]
    [SerializeField] private bool ambientParticlesEnabled = true;

    [Tooltip("正午的全局 2D 光照")]
    [SerializeField] private LightPreset noon = new LightPreset
    {
        color = Color.white,
        intensity = 1f
    };

    [Tooltip("黄昏的全局 2D 光照")]
    [SerializeField] private LightPreset sunset = new LightPreset
    {
        color = new Color(1f, 0.82f, 0.68f),
        intensity = 0.85f
    };

    [Tooltip("半夜的全局 2D 光照")]
    [SerializeField] private LightPreset midnight = new LightPreset
    {
        color = new Color(0.47f, 0.59f, 0.82f),
        intensity = 0.4f
    };

    #endregion

    #region 当前地图与时段

    /// <summary>当前场景正在使用的地图实例</summary>
    public MapEnvironment CurrentMap { get; private set; }

    /// <summary>当前目标时段</summary>
    public MapTimeOfDay CurrentTime { get; private set; } = MapTimeOfDay.Noon;

    /// <summary>当前全局光照参数；无须读取具体的 Light2D 实例</summary>
    public MapLightState CurrentLighting { get; private set; }

    /// <summary>地图背景对非受光材质使用的着色；不存在地图时为白色</summary>
    public Color CurrentBackgroundTint => CurrentMap != null ? CurrentMap.BackgroundTint : Color.white;

    /// <summary>全局光照参数变化通知，供自定义材质或特效订阅</summary>
    public event Action<MapLightState> LightingChanged;

    /// <summary>过渡开始时的光照</summary>
    private MapLightState transitionStart;
    /// <summary>要达到的光照</summary>
    private LightPreset transitionTarget;
    /// <summary>本次过渡的总秒数</summary>
    private float transitionSeconds;
    /// <summary>本次过渡已用秒数</summary>
    private float transitionElapsed;

    #endregion

    #region 地图生命周期

    /// <summary>初始化当前光照状态，地图对象随场景释放，无需跨场景保留</summary>
    protected override void Awake()
    {
        base.Awake();
        if (Instance != this) return;
        CurrentLighting = new MapLightState(CurrentTime, noon.color, noon.intensity);
    }

    /// <summary>从场景配置中随机生成一张地图，并将其设为当前地图</summary>
    /// <param name="map">生成的地图实例；失败时为空</param>
    /// <returns>成功找到预制体、相机并生成地图时为真</returns>
    public bool TryCreateRandomMap(out MapEnvironment map)
    {
        map = null;
        if (mapCamera == null || mapPrefabs == null || mapPrefabs.Length == 0)
        {
            Debug.LogError("地图管理器缺少相机或地图预制体配置。", this);
            return false;
        }

        int validCount = 0;
        foreach (MapEnvironment prefab in mapPrefabs)
            if (prefab != null) validCount++;
        if (validCount == 0)
        {
            Debug.LogError("地图管理器没有可用的地图预制体。", this);
            return false;
        }

        int selected = UnityEngine.Random.Range(0, validCount);
        foreach (MapEnvironment prefab in mapPrefabs)
        {
            if (prefab == null) continue;
            if (selected-- != 0) continue;
            return TryCreateMap(prefab, out map);
        }

        return false;
    }

    /// <summary>按指定预制体创建地图，供非随机的场景流程使用</summary>
    /// <param name="prefab">需要创建的地图预制体</param>
    /// <param name="map">创建的地图实例；失败时为空</param>
    /// <returns>地图与相机均有效且生成成功时为真</returns>
    public bool TryCreateMap(MapEnvironment prefab, out MapEnvironment map)
    {
        map = null;
        if (prefab == null || mapCamera == null)
        {
            Debug.LogError("创建地图时缺少预制体或地图相机。", this);
            return false;
        }

        map = Instantiate(prefab, transform);
        SetCurrentMap(map);
        return true;
    }

    /// <summary>接管外部已生成的地图，供后续关卡生成系统调用</summary>
    /// <param name="map">本场景的地图实例</param>
    public void SetCurrentMap(MapEnvironment map)
    {
        if (map == null || mapCamera == null)
        {
            Debug.LogError("接管地图时缺少地图实例或相机。", this);
            return;
        }

        if (CurrentMap != null && CurrentMap != map)
            Destroy(CurrentMap.gameObject);

        CurrentMap = map;
        CurrentMap.Initialize(mapCamera, focusTarget != null ? focusTarget : mapCamera.transform);
        CurrentMap.SetAmbientParticlesEnabled(ambientParticlesEnabled);
        SetTimeOfDay(CurrentMap.InitialTime, 0f);
    }

    /// <summary>调整背景和环境粒子的跟随目标</summary>
    /// <param name="focus">新的跟随目标；为空时跟随地图相机</param>
    public void SetFocus(Transform focus)
    {
        focusTarget = focus;
        if (CurrentMap != null && mapCamera != null)
            CurrentMap.SetFocus(focusTarget != null ? focusTarget : mapCamera.transform, mapCamera);
    }

    /// <summary>统一开启或停止当前地图的环境粒子</summary>
    /// <param name="enabledForMap">是否生成环境粒子</param>
    public void SetAmbientParticlesEnabled(bool enabledForMap)
    {
        ambientParticlesEnabled = enabledForMap;
        if (CurrentMap != null) CurrentMap.SetAmbientParticlesEnabled(enabledForMap);
    }

    #endregion

    #region 统一时间与光照

    /// <summary>切换时段，统一驱动背景、天空与地图内的全局 2D 光</summary>
    /// <param name="time">目标时段</param>
    /// <param name="seconds">渐变秒数；零表示立即切换</param>
    public void SetTimeOfDay(MapTimeOfDay time, float seconds = 1f)
    {
        CurrentTime = time;
        if (CurrentMap != null) CurrentMap.SetTimeOfDay(time, seconds);

        transitionTarget = GetPreset(time);
        if (seconds <= 0f)
        {
            transitionSeconds = 0f;
            ApplyLighting(transitionTarget.color, transitionTarget.intensity);
            return;
        }

        transitionStart = CurrentLighting;
        transitionSeconds = seconds;
        transitionElapsed = 0f;
    }

    /// <summary>逐帧推进光照渐变，使其与背景控制器使用相同的平滑曲线</summary>
    private void Update()
    {
        if (transitionSeconds <= 0f) return;
        transitionElapsed = Mathf.Min(transitionElapsed + Time.deltaTime, transitionSeconds);
        float blend = Mathf.SmoothStep(0f, 1f, transitionElapsed / transitionSeconds);
        ApplyLighting(Color.Lerp(transitionStart.Color, transitionTarget.color, blend),
            Mathf.Lerp(transitionStart.Intensity, transitionTarget.intensity, blend));
        if (transitionElapsed >= transitionSeconds) transitionSeconds = 0f;
    }

    /// <summary>读取指定时段的全局光配置</summary>
    /// <param name="time">目标时段</param>
    /// <returns>对应的光照预设</returns>
    private LightPreset GetPreset(MapTimeOfDay time)
    {
        switch (time)
        {
            case MapTimeOfDay.Sunset: return sunset;
            case MapTimeOfDay.Midnight: return midnight;
            default: return noon;
        }
    }

    /// <summary>应用光照并通知依赖全局参数的其他系统</summary>
    /// <param name="color">当前颜色</param>
    /// <param name="intensity">当前强度</param>
    private void ApplyLighting(Color color, float intensity)
    {
        CurrentLighting = new MapLightState(CurrentTime, color, Mathf.Max(0f, intensity));
        if (CurrentMap != null)
            CurrentMap.ApplyGlobalLight(CurrentLighting.Color, CurrentLighting.Intensity);
        LightingChanged?.Invoke(CurrentLighting);
    }

    #endregion
}
