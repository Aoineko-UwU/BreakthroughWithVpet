using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 桌宠受击与生命表现
/// - 订阅生命及增益事件，更新头像、血条、一拳图标、受伤颜色和飘字
/// </summary>
[RequireComponent(typeof(VpetHealthSystem))]
public sealed class VpetPresentation : MonoBehaviour
{
    #region 表现引用

    [Tooltip("生命值滑条")]
    [SerializeField] private Slider _sliderHealthBar;
    [Tooltip("滑条的填充图像")]
    [SerializeField] private Image _sliderHealthFill;
    [Tooltip("左上角的状态头像")]
    [SerializeField] private Image _stateAvatar;
    [Tooltip("生命不低于七成时的头像")]
    [SerializeField] private Sprite _healthy;
    [Tooltip("生命在三成到七成之间时的头像")]
    [SerializeField] private Sprite _normal;
    [Tooltip("生命低于三成时的头像")]
    [SerializeField] private Sprite _bad;
    [Tooltip("受击变色的桌宠渲染器")]
    [SerializeField] private SpriteRenderer vpetSpriteRenderer;
    [Tooltip("进食前景手部，受击时跟随身体变色")]
    [SerializeField] private SpriteRenderer handRenderer;
    [Tooltip("伤害和治疗数字预制体")]
    [SerializeField] private GameObject figureTextPrefab;
    [Tooltip("强化普通攻击生效时的一拳图标")]
    [SerializeField] private GameObject onePunchState;
    /// <summary>当前桌宠的事件源</summary>
    private VpetHealthSystem health;
    /// <summary>承载血量飘字的画布</summary>
    private Transform figures;
    /// <summary>受击闪烁前的原始颜色</summary>
    private Color rest;
    /// <summary>正在播放的闪烁协程</summary>
    private Coroutine flash;

    #endregion

    #region 事件订阅与表现

    /// <summary>身体和前景手部共用受击色，物品保留原色。</summary>
    /// <param name="color">角色叠加色。</param>
    private void SetTint(Color color)
    {
        if (vpetSpriteRenderer) vpetSpriteRenderer.color = color;
        if (handRenderer) handRenderer.color = color;
    }

    /// <summary>重新启用时按当前数值重建界面，首次初始化由生命系统通知</summary>
    private void OnEnable()
    {
        health = GetComponent<VpetHealthSystem>();
        rest = vpetSpriteRenderer.color;
        figures = GameObject.FindGameObjectWithTag("FigureCanvas")?.transform;
        health.OnHealthChanged += ShowHealth;
        health.OnFigure += ShowFigure;
        health.Effects.OnStatChanged += ShowStatus;
        if (health.MaxHealth > 0) ShowHealth(health.CurrentHealth, health.MaxHealth);
        ShowStatus(VpetStat.OnePunch);
    }

    /// <summary>解绑本实例并恢复可能被打断的受击颜色</summary>
    private void OnDisable()
    {
        health.OnHealthChanged -= ShowHealth;
        health.OnFigure -= ShowFigure;
        health.Effects.OnStatChanged -= ShowStatus;
        if (flash != null) StopCoroutine(flash);
        flash = null;
        SetTint(rest);
    }

    /// <summary>仅在一拳增益发生变化时更新其图标</summary>
    /// <param name="stat">发生变化的属性</param>
    private void ShowStatus(VpetStat stat)
    {
        if (stat == VpetStat.OnePunch)
            onePunchState.SetActive(health.Effects.Value(stat) > 1);
    }

    /// <summary>按原有七成与三成分界同步头像、颜色和滑条</summary>
    /// <param name="value">当前生命</param>
    /// <param name="max">生命上限</param>
    private void ShowHealth(float value, float max)
    {
        _sliderHealthBar.maxValue = max;
        _sliderHealthBar.value = value;
        float ratio = value / max;
        _stateAvatar.sprite = ratio >= .7f ? _healthy : ratio >= .3f ? _normal : _bad;
        _sliderHealthFill.color = ratio >= .7f ? new Color32(134, 223, 191, 255)
            : ratio >= .3f ? new Color32(255, 205, 133, 255) : new Color32(255, 117, 139, 255);
    }

    /// <summary>受击时播放闪烁和音效，使用对象池生成数值提示</summary>
    /// <param name="amount">需要显示的数值</param>
    /// <param name="hurt">是否为受击提示</param>
    private void ShowFigure(float amount, bool hurt)
    {
        if (hurt)
        {
            AudioManager.Instance.PlaySound("getHurt");
            if (flash != null) StopCoroutine(flash);
            flash = StartCoroutine(Flash());
        }
        if (!figures) return;
        var obj = ObjectPoolManager.GetOrCreate().Spawn(figureTextPrefab, transform.position + Vector3.up, Quaternion.identity, figures);
        var tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.SetText(amount.ToString());
        tmp.color = hurt ? new Color(1, .4f, .4f) : new Color(.4f, 1, .5f);
    }

    /// <summary>短暂染红桌宠，随后恢复原始颜色</summary>
    /// <returns>控制受击闪烁时长的迭代器</returns>
    private IEnumerator Flash()
    {
        SetTint(new Color(1, .5f, .5f));
        yield return new WaitForSeconds(.3f);
        SetTint(rest);
        flash = null;
    }

    #endregion
}
