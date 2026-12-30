using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class SceneQuality : MonoBehaviour
{
    private readonly Dictionary<Light2D, (bool shadows, bool volume)> initial = new();
    private UniversalAdditionalCameraData cameraData;
    private bool originalPost, originalHdr;
    private Volume volume;
    private VolumeProfile profile;

    private void Awake()
    {
        var cam = GetComponent<Camera>();
        cameraData = cam.GetUniversalAdditionalCameraData();
        originalPost = cameraData.renderPostProcessing;
        originalHdr = cam.allowHDR;
    }

    private void Start() => Apply(DisplayOptions.Quality);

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

    private void OnDestroy()
    {
        if (!profile) return;
        foreach (var effect in profile.components) Destroy(effect);
        Destroy(profile);
    }
}
