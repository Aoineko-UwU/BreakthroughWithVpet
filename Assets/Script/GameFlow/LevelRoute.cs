using UnityEngine;

/// <summary>
/// 正式关卡实例
/// - 提供关卡内的标记点并接收当前主题的远景，随壳场景一起卸载
/// </summary>
public sealed class LevelRoute : MonoBehaviour
{
    #region 场景绑定

    [Tooltip("桌宠的出生点，也用作首个重生点")]
    public Transform spawn;
    [Tooltip("终点旗杆的底部锚点")]
    public Transform finish;
    [Tooltip("关卡的进度与音乐配置")]
    public MapConfig config;
    [Tooltip("森林静态模块的父节点，不包含角色、敌人或交互物")]
    public GameObject forestScenery;
    [Tooltip("森林起点的火焰，未布置时留空")]
    public SpriteRenderer campfire;
    [Tooltip("接收主题背景的精灵，可用多个连续的湖岸段")]
    public SpriteRenderer[] scenery = System.Array.Empty<SpriteRenderer>();

    /// <summary>将关卡清单里的背景分配给实例，不在配置或关卡内直接引用主题纹理</summary>
    /// <param name="sprite">已预热的主题远景</param>
    public void Bind(Sprite sprite)
    {
        foreach (var layer in scenery)
            if (layer) layer.sprite = sprite;
    }

    #endregion
}
