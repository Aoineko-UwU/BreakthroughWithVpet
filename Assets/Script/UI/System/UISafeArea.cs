using UnityEngine;

#region 安全区布局

/// <summary>
/// 界面安全区
/// - 把全屏父节点下的交互内容限制在视口与设备安全区的交集内
/// </summary>
[ExecuteAlways, RequireComponent(typeof(RectTransform)), DefaultExecutionOrder(-9000)]
public sealed class UISafeArea : MonoBehaviour
{
    /// <summary>调整锚点的内容矩形</summary>
    private RectTransform target;
    /// <summary>上次使用的安全矩形</summary>
    private Rect lastBounds;
    /// <summary>上次同步的屏幕像素尺寸</summary>
    private Vector2Int lastSize;

    /// <summary>缓存矩形并强制首次布局</summary>
    private void OnEnable()
    {
        target = (RectTransform)transform;
        lastSize = default;
        Update();
    }

    /// <summary>屏幕尺寸或安全范围变化时重新计算锚点</summary>
    private void Update()
    {
        int w = Screen.width, h = Screen.height;
        if (w <= 0 || h <= 0) return;
        Rect bounds = GameViewport.SafeBounds(w, h, Screen.safeArea);
        if (lastSize.x == w && lastSize.y == h && lastBounds == bounds) return;
        lastSize = new Vector2Int(w, h);
        lastBounds = bounds;
        target.anchorMin = new Vector2(bounds.xMin / w, bounds.yMin / h);
        target.anchorMax = new Vector2(bounds.xMax / w, bounds.yMax / h);
        target.offsetMin = target.offsetMax = Vector2.zero;
    }
}

#endregion
