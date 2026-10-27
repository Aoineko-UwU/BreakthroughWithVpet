using UnityEngine;

/// <summary>
/// 植被摆动参数
/// - 向共享植被材质提供当前精灵的根部与高度，使摆动幅度从根部向顶端递增。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class VegetationSway : MonoBehaviour
{
    #region 配置

    [Tooltip("植被顶端的最大水平摆幅，单位为精灵本地单位。")]
    [SerializeField, Min(0f)] private float amplitude = 0.025f;

    [Tooltip("每秒摆动的相位速度。")]
    [SerializeField, Min(0f)] private float frequency = 1.2f;

    [Tooltip("各植被实例的错峰相位。")]
    [SerializeField] private float phase;

    #endregion

    #region 材质参数

    /// <summary>启用时设置当前精灵的独立参数，不复制共享材质。</summary>
    private void OnEnable()
    {
        ApplyProperties();
    }

#if UNITY_EDITOR
    /// <summary>在编辑器调整参数时同步预览。</summary>
    private void OnValidate()
    {
        ApplyProperties();
    }
#endif

    /// <summary>依据精灵本地边界计算固定根部和摆动高度。</summary>
    private void ApplyProperties()
    {
        SpriteRenderer renderer = GetComponent<SpriteRenderer>();
        if (renderer == null || renderer.sprite == null) return;

        MaterialPropertyBlock properties = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(properties);
        properties.SetFloat("_WindBaseY", renderer.sprite.bounds.min.y);
        properties.SetFloat("_WindHeight", Mathf.Max(0.0001f, renderer.sprite.bounds.size.y));
        properties.SetFloat("_WindAmplitude", amplitude);
        properties.SetFloat("_WindSpeed", frequency);
        properties.SetFloat("_WindPhase", phase);
        renderer.SetPropertyBlock(properties);
    }

    #endregion
}
