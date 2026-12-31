using UnityEngine;

/// <summary>
/// 模块上的局部微光
/// - 只调透明度，保留挂点位置、暖色和基础亮度。相邻灯按所在位置错开节奏
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class ModuleGlow : MonoBehaviour
{
    #region 灯光参数

    [Tooltip("一轮明暗变化所需的秒数")]
    [SerializeField, Min(.5f)] private float period = 3.8f;
    [Tooltip("相对基础亮度的最大波动比例")]
    [SerializeField, Range(0, .4f)] private float amplitude = .18f;
    /// <summary>挂点精灵和作者预设的颜色</summary>
    private SpriteRenderer glow;
    /// <summary>每次回收时恢复的原色</summary>
    private Color original;
    /// <summary>光照随白天减弱，未接入昼夜环境时使用原亮度</summary>
    private float strength = 1;

    #endregion

    #region 可见范围内的局部光效

    /// <summary>首次启用时保留美术设定的基色</summary>
    private void Awake()
    {
        glow = GetComponent<SpriteRenderer>();
        original = glow.color;
    }

    /// <summary>接收环境的日照权重，无需单独查找场景或相机</summary>
    /// <param name="day">正午为一，黄昏至夜间为零</param>
    public void SetDaylight(float day) => strength = Mathf.Lerp(1, .34f, day);

    /// <summary>流畅档采用静态光晕，其余档位缓慢起伏</summary>
    private void LateUpdate()
    {
        if (!glow.isVisible) return;
        float phase = transform.position.x * .73f + Time.time * (Mathf.PI * 2 / Mathf.Max(.5f, period));
        float pulse = DisplayOptions.Quality == 1 ? 1 : 1 + amplitude * Mathf.Sin(phase);
        Color tint = original;
        tint.a *= strength * pulse;
        glow.color = tint;
    }

    /// <summary>使复用的模块从预设亮度开始</summary>
    private void OnDisable()
    {
        if (glow) glow.color = original;
        strength = 1;
    }

    #endregion
}
