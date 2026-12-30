using UnityEngine;
using UnityEngine.Rendering.Universal;

#region 接触光影

/// <summary>
/// 角色接触光影
/// - 根据角色与地面的距离和法线更新阴影与补光
/// </summary>
public sealed class GroundLighting : MonoBehaviour
{
    [Tooltip("贴合地表的投影精灵")]
    [SerializeField] private SpriteRenderer shade;
    [Tooltip("高画质使用的角色补光")]
    [SerializeField] private Light2D fill;
    /// <summary>追踪的桌宠节点</summary>
    private Transform target;
    /// <summary>射线检测用的地面和平台层掩码</summary>
    private int mask;

    /// <summary>查找桌宠并按当前画质初始化光影</summary>
    private void Awake()
    {
        mask = LayerMask.GetMask("Ground", "PlatformGround");
        target = GameObject.FindGameObjectWithTag("Vpet")?.transform;
        shade.enabled = false;
        Apply(DisplayOptions.Quality);
    }

    /// <summary>切换阴影更新和高画质补光</summary>
    /// <param name="quality">画质下标，依次为默认、流畅和极致</param>
    public void Apply(int quality)
    {
        enabled = target && quality != 1;
        if (!enabled) shade.enabled = false;
        fill.enabled = enabled && quality == 2;
    }

    /// <summary>让投影贴近有效地面并在腾空时减淡</summary>
    private void LateUpdate()
    {
        if (!target || !target.gameObject.activeInHierarchy)
        {
            shade.enabled = fill.enabled = false;
            return;
        }
        var pos = target.position;
        fill.transform.position = pos + new Vector3(-.4f, .6f, 0);
        fill.enabled = DisplayOptions.Quality == 2;
        var hit = Physics2D.Raycast(pos, Vector2.down, 2.4f, mask);
        shade.enabled = hit.collider && hit.normal.y > .38f;
        if (!shade.enabled) return;
        float opacity = 1 - Mathf.InverseLerp(1, 2.4f, hit.distance);
        shade.transform.position = hit.point + hit.normal * .025f;
        shade.transform.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
        shade.color = new Color(.08f, .035f, .13f, opacity * (fill.enabled ? .85f : .66f));
    }
}

#endregion
