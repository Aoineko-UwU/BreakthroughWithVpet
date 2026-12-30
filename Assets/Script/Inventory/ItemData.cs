using UnityEngine;

/// <summary>
/// 道具使用方式
/// - 区分可旋转的放置预览与直接投掷
/// </summary>
public enum ItemPlacement
{
    /// <summary>拖动并放置实体</summary>
    Place,
    /// <summary>从角色位置投向指针</summary>
    Throw
}

/// <summary>
/// 物品数据类
/// - 配置道具编号、图标、实体预制体、预览精灵与实体缩放。
/// </summary>
[CreateAssetMenu(fileName = "NewItemData", menuName = "Inventory/ItemData")]
public class ItemData : ScriptableObject
{
    #region 物品配置

    [Tooltip("物品稳定编号，保留存档与旧配置对应关系")]
    public int itemID;

    [Tooltip("物品栏中显示的图标。")]
    public Sprite icon;

    [Tooltip("物品放置或生成时使用的场景预制体。")]
    public GameObject prefab;

    [Tooltip("创建拖拽预览时显示的精灵图。")]
    public Sprite entitySprite;

    [Tooltip("生成场景实体时使用的缩放值。")]
    public float entityScale = 1.0f;

    [Tooltip("选择预览放置或直接投掷")]
    public ItemPlacement placement;

    [Tooltip("食物效果表，只抽取一个正权重条目，普通道具留空")]
    public FoodEffectConfig[] foodEffects = System.Array.Empty<FoodEffectConfig>();

    #endregion
}
