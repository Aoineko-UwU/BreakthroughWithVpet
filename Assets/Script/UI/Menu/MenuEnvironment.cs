using UnityEngine;

/// <summary>
/// 主菜单环境
/// - 管理主题背景、相机取景与桌宠出生参考点，并将出生位置限制在相机可视范围内
/// </summary>
public sealed class MenuEnvironment : MapEnvironment
{
    #region 场景配置

    /// <summary>地图内用于定位桌宠的参考点</summary>
    [Tooltip("桌宠出生的参考位置；实际位置会根据相机可视范围和桌宠尺寸修正")]
    [SerializeField] private Transform vpetSpawn;

    /// <summary>此主题使用的背景色</summary>
    [Tooltip("主菜单相机的背景颜色")]
    [SerializeField] private Color backgroundColor = Color.cyan;

    /// <summary>此主题相对主菜单相机初始位置的垂直取景偏移</summary>
    [Tooltip("主菜单相机相对场景初始位置的垂直取景偏移；负值会让地面在画面中更靠上")]
    [SerializeField] private float cameraVerticalOffset;

    /// <summary>供主菜单入场动画计算虚拟相机的落点</summary>
    public float CameraVerticalOffset => cameraVerticalOffset;

    #endregion

    #region 环境应用

    /// <summary>将地图主题背景色应用到主菜单相机，并交给背景控制器跟随视野</summary>
    /// <param name="menuCamera">负责渲染主菜单的相机</param>
    /// <param name="focus">背景与粒子的跟随目标</param>
    public override void Initialize(Camera menuCamera, Transform focus)
    {
        menuCamera.clearFlags = CameraClearFlags.SolidColor;
        menuCamera.backgroundColor = backgroundColor;
        base.Initialize(menuCamera, focus);
    }

    /// <summary>按角色当前渲染尺寸计算屏幕内的安全出生位置</summary>
    /// <param name="menuCamera">负责渲染主菜单的正交相机</param>
    /// <param name="vpetRenderer">新生成桌宠的精灵渲染器</param>
    /// <returns>保留参考点深度且不超出相机边界的世界坐标</returns>
    public Vector3 GetSafeSpawnPosition(Camera menuCamera, SpriteRenderer vpetRenderer)
    {
        Vector3 preferred = vpetSpawn != null ? vpetSpawn.position : transform.position;
        Bounds petBounds = vpetRenderer.bounds;
        float distance = Mathf.Abs(preferred.z - menuCamera.transform.position.z);
        Vector3 bottomLeft = menuCamera.ViewportToWorldPoint(new Vector3(0f, 0f, distance));
        Vector3 topRight = menuCamera.ViewportToWorldPoint(new Vector3(1f, 1f, distance));
        const float margin = 0.15f;

        float minX = bottomLeft.x + petBounds.extents.x + margin;
        float maxX = topRight.x - petBounds.extents.x - margin;
        float minY = bottomLeft.y + petBounds.extents.y + margin;
        float maxY = topRight.y - petBounds.extents.y - margin;

        // 极窄视口无法完整容纳角色时，至少让角色居中，而不是把它推到屏幕外
        preferred.x = minX <= maxX ? Mathf.Clamp(preferred.x, minX, maxX) : (bottomLeft.x + topRight.x) * 0.5f;
        preferred.y = minY <= maxY ? Mathf.Clamp(preferred.y, minY, maxY) : (bottomLeft.y + topRight.y) * 0.5f;
        return preferred;
    }

    #endregion
}
