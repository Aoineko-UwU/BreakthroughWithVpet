using UnityEngine;

/// <summary>挂在全屏父节点的直接子级，交互内容只使用有效画面和设备安全区的交集。</summary>
[ExecuteAlways, RequireComponent(typeof(RectTransform)), DefaultExecutionOrder(-9000)]
public sealed class UISafeArea : MonoBehaviour
{
    private RectTransform target;
    private Rect lastBounds;
    private Vector2Int lastSize;

    private void OnEnable()
    {
        target = (RectTransform)transform;
        lastSize = default;
        Update();
    }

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
