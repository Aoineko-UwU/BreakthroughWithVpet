using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 像素图标对齐
/// - 按屏幕像素调整简单精灵的四个顶点，保留布局和按钮点击范围
/// </summary>
[RequireComponent(typeof(Image)), DisallowMultipleComponent]
public sealed class PixelIcon : BaseMeshEffect
{
    #region 画布缩放

    /// <summary>上次绘制的屏幕比例与位置，包含窗口和父级动效的影响</summary>
    private Vector2 scale, origin;

    /// <summary>父节点变换不一定触发布局重算，移动或缩放时单独更新图标</summary>
    private void LateUpdate()
    {
        if (scale != (Vector2)transform.lossyScale || origin != (Vector2)transform.position)
            graphic.SetVerticesDirty();
    }

    /// <summary>在叠加画布内选择方形像素的整数倍率，将左下角落在整像素上</summary>
    /// <param name="vertices">由 Image 生成的局部顶点</param>
    public override void ModifyMesh(VertexHelper vertices)
    {
        scale = transform.lossyScale;
        origin = transform.position;
        if (!IsActive() || vertices.currentVertCount != 4 || scale.x <= 0 || scale.y <= 0) return;
        var image = (Image)graphic;
        var sprite = image.overrideSprite;
        if (!sprite || image.type != Image.Type.Simple || !image.canvas ||
            image.canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay) return;

        Vector2 size = sprite.rect.size;
        Rect bounds = image.rectTransform.rect;
        float fit = Mathf.Min(bounds.width * scale.x / size.x, bounds.height * scale.y / size.y);
        // 头像周围留有少量内边距。极窄窗口容不下原图时优先避免越界
        int multiple = Mathf.Min(Mathf.RoundToInt(fit), Mathf.FloorToInt(fit * 1.25f));
        if (multiple < 1) return;
        Vector2 pixels = size * multiple;
        Vector2 corner = origin + Vector2.Scale(bounds.center, scale) - pixels * .5f;
        corner = new Vector2(Mathf.Round(corner.x), Mathf.Round(corner.y));
        UIVertex vertex = default;
        for (int i = 0; i < 4; i++)
        {
            vertices.PopulateUIVertex(ref vertex, i);
            Vector3 point = vertex.position;
            point.x = (corner.x + (point.x > bounds.center.x ? pixels.x : 0) - origin.x) / scale.x;
            point.y = (corner.y + (point.y > bounds.center.y ? pixels.y : 0) - origin.y) / scale.y;
            vertex.position = point;
            vertices.SetUIVertex(vertex, i);
        }
    }

    #endregion
}
