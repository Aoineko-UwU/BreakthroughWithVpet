using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 地图环境基类
/// - 提供地图背景、环境粒子与 URP 2D 全局光照的统一接入点
/// </summary>
public class MapEnvironment : MonoBehaviour
{
    #region 地图组件

    /// <summary>地图背景控制器；由其管理背景拼接、天空及环境粒子的生命周期</summary>
    private BackgroundControl background;

    /// <summary>当前地图内负责照亮受光精灵和 Tilemap 的全局光</summary>
    private Light2D[] globalLights;

    /// <summary>预制体配置的初始时段</summary>
    public MapTimeOfDay InitialTime => FindBackground() != null ? background.InitialTime : MapTimeOfDay.Noon;

    /// <summary>当前时段下供非受光材质读取的背景着色</summary>
    public Color BackgroundTint => FindBackground() != null ? background.CurrentBackgroundTint : Color.white;

    #endregion

    #region 环境控制

    /// <summary>将地图绑定到相机及跟随目标，并缓存地图内的全局光</summary>
    /// <param name="viewCamera">绘制地图的正交相机</param>
    /// <param name="focus">背景与环境粒子的跟随目标</param>
    public virtual void Initialize(Camera viewCamera, Transform focus)
    {
        if (FindBackground() != null)
            background.SetTarget(focus != null ? focus : viewCamera.transform, viewCamera);

        Light2D[] lights = GetComponentsInChildren<Light2D>(true);
        globalLights = System.Array.FindAll(lights, light => light.lightType == Light2D.LightType.Global);
    }

    /// <summary>更新背景和环境粒子的跟随目标</summary>
    /// <param name="focus">新的世界坐标目标</param>
    /// <param name="viewCamera">绘制地图的相机</param>
    public void SetFocus(Transform focus, Camera viewCamera)
    {
        if (FindBackground() != null)
            background.SetTarget(focus != null ? focus : viewCamera.transform, viewCamera);
    }

    /// <summary>开启或停止当前地图的环境粒子生成</summary>
    /// <param name="enabledForMap">是否启用环境粒子</param>
    public void SetAmbientParticlesEnabled(bool enabledForMap)
    {
        if (FindBackground() != null) background.SetParticlesEnabled(enabledForMap);
    }

    /// <summary>切换地图背景与天空的时段</summary>
    /// <param name="time">目标时段</param>
    /// <param name="seconds">过渡时间；零表示立即切换</param>
    public void SetTimeOfDay(MapTimeOfDay time, float seconds)
    {
        if (FindBackground() != null) background.SetTimeOfDay(time, seconds);
    }

    /// <summary>设置地图内全部全局 2D 光的颜色和强度</summary>
    /// <param name="color">光照颜色</param>
    /// <param name="intensity">光照强度</param>
    public void ApplyGlobalLight(Color color, float intensity)
    {
        if (globalLights == null) return;
        foreach (Light2D light in globalLights)
        {
            if (light == null) continue;
            light.color = color;
            light.intensity = intensity;
        }
    }

    /// <summary>按需找到地图自身的背景控制器</summary>
    /// <returns>背景控制器；没有背景时为空</returns>
    private BackgroundControl FindBackground()
    {
        if (background == null) background = GetComponentInChildren<BackgroundControl>(true);
        return background;
    }

    #endregion
}
