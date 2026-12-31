using UnityEngine;

/// <summary>
/// 森林首关的小背包
/// - 仅在正式首关拾取时写入账号进度，教学赠送不经过这个组件
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public sealed class SmallBagPickup : MonoBehaviour
{
    #region 关卡拾取

    /// <summary>配置独立的背包触发区域</summary>
    private void Reset() => GetComponent<BoxCollider2D>().isTrigger = true;

    /// <summary>已领取的存档重玩时不再出现地面饰品</summary>
    private void Start()
    {
        if (GameProgress.Current.Data.owned.Contains(PlayerProgress.Bag)) gameObject.SetActive(false);
    }

    /// <summary>桌宠走到地面背包时解锁额外格子</summary>
    /// <param name="other">进入背包区域的碰撞体</param>
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Vpet") || !InventoryManager.Instance || !AddressableManager.Instance) return;
        var game = GameManager.Instance;
        if (!game || !game.Accessories.ClaimBag(AddressableManager.Instance.Active?.Level)) return;
        InventoryManager.Instance.EquipBag();
        gameObject.SetActive(false);
    }

    #endregion
}
