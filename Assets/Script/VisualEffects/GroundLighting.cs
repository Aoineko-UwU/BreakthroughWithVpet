using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>只影响显示，脚下接触阴影按地形法线对齐，离地时逐渐消失。</summary>
public sealed class GroundLighting : MonoBehaviour
{
    [SerializeField] private SpriteRenderer shade;
    [SerializeField] private Light2D fill;
    private Transform target;
    private int mask;

    private void Awake()
    {
        mask = LayerMask.GetMask("Ground", "PlatformGround");
        target = GameObject.FindGameObjectWithTag("Vpet")?.transform;
        shade.enabled = false;
        Apply(DisplayOptions.Quality);
    }

    public void Apply(int quality)
    {
        enabled = target && quality != 1;
        if (!enabled) shade.enabled = false;
        fill.enabled = enabled && quality == 2;
    }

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
