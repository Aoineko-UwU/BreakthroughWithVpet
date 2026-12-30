using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

#region 相机与环境画质

/// <summary>
/// 场景画质控制
/// - 随画质切换相机、灯光、粒子和后处理
/// </summary>
public sealed class SceneQuality : MonoBehaviour
{
    /// <summary>每盏灯初始的阴影和体积光开关</summary>
    private readonly Dictionary<Light2D, (bool shadows, bool volume)> initial = new();
    /// <summary>主相机的 URP 扩展数据</summary>
    private UniversalAdditionalCameraData cameraData;
    /// <summary>相机初始的后处理和高动态范围开关</summary>
    private bool originalPost, originalHdr;
    /// <summary>运行时调色效果所在的体积组件</summary>
    private Volume volume;
    /// <summary>调色效果的运行时配置</summary>
    private VolumeProfile profile;

    /// <summary>记录相机的初始渲染设置</summary>
    private void Awake()
    {
        var cam = GetComponent<Camera>();
        cameraData = cam.GetUniversalAdditionalCameraData();
        originalPost = cameraData.renderPostProcessing;
        originalHdr = cam.allowHDR;
    }

    /// <summary>应用已保存的画质预设</summary>
    private void Start() => Apply(DisplayOptions.Quality);

    /// <summary>调整相机效果、灯光、粒子和脚下投影</summary>
    /// <param name="quality">画质下标，依次为默认、流畅和极致</param>
    public void Apply(int quality)
    {
        bool low = quality == 1, high = quality == 2;
        cameraData.renderPostProcessing = high || (!low && originalPost);
        GetComponent<Camera>().allowHDR = high || (!low && originalHdr);
        if (high && !volume)
        {
            var go = new GameObject("Camp grading");
            go.transform.SetParent(transform, false);
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 15;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;
            var bloom = profile.Add<Bloom>();
            bloom.intensity.Override(.115f);
            bloom.threshold.Override(.92f);
            var grade = profile.Add<ColorAdjustments>();
            grade.saturation.Override(4);
            grade.contrast.Override(3);
            var vignette = profile.Add<Vignette>();
            vignette.intensity.Override(.14f);
            vignette.smoothness.Override(.48f);
        }
        if (volume) volume.enabled = high;
        foreach (var light in FindObjectsOfType<Light2D>(true))
        {
            if (light.lightType == Light2D.LightType.Global) continue;
            if (!initial.TryGetValue(light, out var saved))
                initial.Add(light, saved = (light.shadowsEnabled, light.volumeIntensityEnabled));
            light.shadowsEnabled = !low && (high || saved.shadows);
            light.volumeIntensityEnabled = !low && (high || saved.volume);
        }
        var ground = FindObjectOfType<GroundLighting>(true);
        if (ground) ground.Apply(quality);
        if (MapManager.Instance) MapManager.Instance.SetAmbientParticlesEnabled(!low);
        foreach (var background in FindObjectsOfType<BackgroundControl>())
            background.SetParticlesEnabled(!low);
    }

    /// <summary>清理运行期创建的效果资源</summary>
    private void OnDestroy()
    {
        if (!profile) return;
        foreach (var effect in profile.components) Destroy(effect);
        Destroy(profile);
    }
}

#endregion
