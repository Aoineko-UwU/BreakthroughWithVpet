using UnityEngine;

/// <summary>
/// 背景循环滚动
/// - 将两张等宽背景首尾相接，并以取模位移消除重置帧的跳动。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class BackgroundMove : MonoBehaviour
{
    #region 配置

    [Tooltip("背景每秒向左滚动的世界单位；设为 0 可暂停滚动。")]
    [SerializeField] private float speed = 0.6f;

    [Tooltip("第二张等宽背景；未指定时会在运行时自动复制第一张。")]
    [SerializeField] private SpriteRenderer companion;

    #endregion

    #region 运行状态

    private SpriteRenderer primary;
    private Vector3 origin;
    private Vector3 companionOrigin;
    private float width;
    private float distance;

    #endregion

    #region 生命周期

    /// <summary>准备背景副本，并根据实际渲染宽度无缝排布。</summary>
    private void Start()
    {
        primary = GetComponent<SpriteRenderer>();
        if (primary.sprite == null)
        {
            Debug.LogError("背景循环滚动缺少主精灵。", this);
            enabled = false;
            return;
        }

        if (companion == null)
        {
            GameObject copy = new GameObject(name + "_Loop");
            copy.transform.SetParent(transform.parent, false);
            copy.transform.localScale = transform.localScale;
            copy.transform.localRotation = transform.localRotation;
            companion = copy.AddComponent<SpriteRenderer>();
            companion.sprite = primary.sprite;
            companion.color = primary.color;
            companion.sharedMaterial = primary.sharedMaterial;
            companion.sortingLayerID = primary.sortingLayerID;
            companion.sortingOrder = primary.sortingOrder;
            companion.drawMode = primary.drawMode;
            companion.size = primary.size;
            companion.flipX = primary.flipX;
            companion.flipY = primary.flipY;
        }

        if (companion == primary || companion.sprite != primary.sprite || companion.transform.parent != transform.parent)
        {
            Debug.LogError("背景循环滚动需要同一父节点下的两张相同精灵。", this);
            enabled = false;
            return;
        }

        float parentScaleX = transform.parent != null ? Mathf.Abs(transform.parent.lossyScale.x) : 1f;
        width = primary.bounds.size.x / Mathf.Max(parentScaleX, 0.0001f);
        if (width <= 0.0001f)
        {
            Debug.LogError("背景循环滚动的渲染宽度无效。", this);
            enabled = false;
            return;
        }

        origin = transform.localPosition;
        companionOrigin = companion.transform.localPosition;
        companionOrigin.x = origin.x + width;
        companion.transform.localPosition = companionOrigin;
    }

    /// <summary>为已有的第二张背景建立配对，应在本组件 Start 前调用。</summary>
    /// <param name="other">同一父节点下的第二张背景。</param>
    public void Configure(SpriteRenderer other)
    {
        companion = other;
    }

    /// <summary>按累计距离重排两张背景，跨越循环边界时不留空隙。</summary>
    private void Update()
    {
        distance = Mathf.Repeat(distance + speed * Time.deltaTime, width);
        Vector3 first = origin;
        first.x -= distance;
        transform.localPosition = first;

        Vector3 second = companionOrigin;
        second.x -= distance;
        companion.transform.localPosition = second;
    }

    #endregion
}
