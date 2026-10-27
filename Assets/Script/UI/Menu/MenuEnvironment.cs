using UnityEngine;

/// <summary>
/// 主菜单环境
/// - 管理主题背景、相机取景与桌宠出生参考点，并将出生位置限制在相机可视范围内。
/// </summary>
public sealed class MenuEnvironment : MonoBehaviour
{
    #region 场景配置

    /// <summary>地图内用于定位桌宠的参考点。</summary>
    [Tooltip("桌宠出生的参考位置；实际位置会根据相机可视范围和桌宠尺寸修正。")]
    [SerializeField] private Transform vpetSpawn;

    /// <summary>此主题使用的背景色。</summary>
    [Tooltip("主菜单相机的背景颜色。")]
    [SerializeField] private Color backgroundColor = Color.cyan;

    /// <summary>此主题相对主菜单相机初始位置的垂直取景偏移。</summary>
    [Tooltip("主菜单相机相对场景初始位置的垂直取景偏移；负值会让地面在画面中更靠上。")]
    [SerializeField] private float cameraVerticalOffset;

    /// <summary>避免同一环境重复应用时让相机偏移累加。</summary>
    private Camera configuredCamera;

    #endregion

    #region 环境应用

    /// <summary>为已有的成对背景配置无缝循环，避免编辑器预制体保存时改变布景。</summary>
    private void Awake()
    {
        SpriteRenderer[] backgrounds = GetComponentsInChildren<SpriteRenderer>(true);
        SpriteRenderer first = null;
        for (int i = 0; i < backgrounds.Length; i++)
        {
            SpriteRenderer candidate = backgrounds[i];
            if (candidate.sortingLayerName != "Background" || candidate.sprite == null) continue;
            if (first == null)
            {
                first = candidate;
                continue;
            }

            if (candidate.sprite != first.sprite || candidate.transform.parent != first.transform.parent) continue;
            BackgroundMove scroll = first.GetComponent<BackgroundMove>();
            if (scroll == null) scroll = first.gameObject.AddComponent<BackgroundMove>();
            scroll.Configure(candidate);
            break;
        }
    }

    /// <summary>将地图主题的背景色与取景偏移应用到主菜单相机。</summary>
    /// <param name="menuCamera">负责渲染主菜单的相机。</param>
    public void ApplyBackground(Camera menuCamera)
    {
        menuCamera.clearFlags = CameraClearFlags.SolidColor;
        menuCamera.backgroundColor = backgroundColor;
        if (configuredCamera == menuCamera) return;
        menuCamera.transform.position += Vector3.up * cameraVerticalOffset;
        configuredCamera = menuCamera;
    }

    /// <summary>按角色当前渲染尺寸计算屏幕内的安全出生位置。</summary>
    /// <param name="menuCamera">负责渲染主菜单的正交相机。</param>
    /// <param name="vpetRenderer">新生成桌宠的精灵渲染器。</param>
    /// <returns>保留参考点深度且不超出相机边界的世界坐标。</returns>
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

        // 极窄视口无法完整容纳角色时，至少让角色居中，而不是把它推到屏幕外。
        preferred.x = minX <= maxX ? Mathf.Clamp(preferred.x, minX, maxX) : (bottomLeft.x + topRight.x) * 0.5f;
        preferred.y = minY <= maxY ? Mathf.Clamp(preferred.y, minY, maxY) : (bottomLeft.y + topRight.y) * 0.5f;
        return preferred;
    }

    #endregion
}
