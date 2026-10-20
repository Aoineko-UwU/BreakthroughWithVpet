using UnityEngine;

/// <summary>
/// UI内容尺寸适配类
/// - 在安全区内按设计尺寸等比缩放窗口内容，避免窄屏裁切按钮和标题。
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public sealed class UIContentFit : MonoBehaviour
{
    #region 尺寸配置

    [Tooltip("内容预制体的设计宽高。")]
    [SerializeField] private Vector2 designSize = new Vector2(740f, 510f);

    [Tooltip("空间足够时使用的内容缩放比例，与菜单的视觉尺寸保持一致。")]
    [Min(0.1f)]
    [SerializeField] private float preferredScale = 1.5f;

    [Tooltip("内容与安全区边缘的间距，单位为画布坐标。")]
    [Min(0f)]
    [SerializeField] private float margin = 24f;

    /// <summary>当前内容节点。</summary>
    private RectTransform content;

    #endregion

    #region 安全区内缩放

    /// <summary>启用后立即适配当前可用尺寸。</summary>
    private void OnEnable() => ApplySize();

    /// <summary>在安全区组件更新后适配窗口尺寸变化。</summary>
    private void LateUpdate() => ApplySize();

    /// <summary>按父级安全区可用尺寸计算等比缩放，不修改安全区锚点。</summary>
    private void ApplySize()
    {
        if (content == null)
            content = (RectTransform)transform;
        if (content.parent is not RectTransform parent || parent.rect.width <= 0f || parent.rect.height <= 0f)
            return;

        Vector2 size = new Vector2(Mathf.Max(1f, designSize.x), Mathf.Max(1f, designSize.y));
        float scale = Mathf.Min(preferredScale,
            Mathf.Max(1f, parent.rect.width - margin * 2f) / size.x,
            Mathf.Max(1f, parent.rect.height - margin * 2f) / size.y);
        content.sizeDelta = size;
        content.localScale = Vector3.one * scale;
    }

    #endregion
}
