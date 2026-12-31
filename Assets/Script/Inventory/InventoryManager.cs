using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 物品栏管理类
/// - 管理道具池和物品列表，按难度定时补充物品并刷新格子图标。
/// </summary>
public class InventoryManager : Singleton<InventoryManager>
{
    #region 配置与运行状态

    [Tooltip("随机抽取物品的数据池；随机获取前必须配置至少一个条目。")]
    public List<ItemData> allItemPool;

    [Tooltip("当前物品栏条目列表。")]
    public List<ItemData> slots = new List<ItemData>();

    [Tooltip("物品栏允许容纳的条目上限。")]
    public int totalSlotCount = 3;

    /// <summary>场景中的物品栏格子缓存。</summary>
    private SlotUI[] slotUIs;

    #endregion

    #region 生命周期

    /// <summary>
    /// 注册场景单例；仅有效实例缓存场景中的物品栏格子。
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        if (Instance != this)
            return;

        while (slots.Count < totalSlotCount) slots.Add(null);
        slotUIs = FindObjectsOfType<SlotUI>(true);
    }

    /// <summary>
    /// 初始化当前难度对应的物品补充间隔。
    /// </summary>
    private void Start()
    {
        if (GameManager.Instance && GameManager.Instance.Accessories.Bag) EquipBag();
        else if (!GetComponent<TutorialDirector>())
            foreach (var slot in slotUIs)
                if (slot && slot.index == totalSlotCount) slot.gameObject.SetActive(false);
        InitValueBasedDifficulty();
        RefreshUI();
    }

    /// <summary>
    /// 推进物品补充计时。
    /// </summary>
    private void Update()
    {
        AddItemTimerSet();      //添加道具计时器
    }

    #endregion

    #region 随机补充与难度配置

    /// <summary>道具添加计时器。</summary>
    private float itemAddTimer;

    /// <summary>道具添加间隔。</summary>
    private float itemAddCD = 5f;

    /// <summary>
    /// 根据难度设置自动补充物品的间隔。
    /// </summary>
    private void InitValueBasedDifficulty()
    {
        itemAddCD = GameDifficultySystem.Instance.CurrentConfig.itemAddCooldown;
    }

    /// <summary>
    /// 允许玩家操作时递减补充计时器，到期后重置间隔并尝试添加随机物品。
    /// </summary>
    private void AddItemTimerSet()
    {
        if (!GameManager.Instance.isAllowPlayerControl) return;

        itemAddTimer -= Time.deltaTime;

        //计时器完成时刷新并添加物品
        if (itemAddTimer <= 0)
        {
            itemAddTimer = itemAddCD;  //刷新计时器CD
            TryAddRandomItem();
        }
    }

    /// <summary>
    /// 物品栏未满时从物品池随机追加一个条目并刷新图标；要求物品池非空。
    /// </summary>
    private void TryAddRandomItem()
    {
        int empty = slots.IndexOf(null);
        if (empty < 0 || allItemPool.Count == 0) return;

        int rand = Random.Range(0, allItemPool.Count);  //随机获取物品池相关的ID随机数
        slots[empty] = allItemPool[rand];                   //添加到物品栏
        RefreshUI();                                    //刷新UI
    }

    #endregion

    #region 物品操作与界面同步

    /// <summary>
    /// 清空指定格子并刷新图标，其他格子保留原位。
    /// </summary>
    /// <param name="index">待移除物品在列表中的零基索引。</param>
    public void RemoveAt(int index)
    {
        if (index == totalSlotCount) stored = null;
        else if (index >= 0 && index < slots.Count) slots[index] = null;
        RefreshUI();
    }

    /// <summary>本场景额外开放的单格背包，和普通格分开补货</summary>
    private bool hasBag;
    /// <summary>临时保存的物品，不写入存档</summary>
    private ItemData stored;

    /// <summary>领取本局的小背包</summary>
    public void EquipBag()
    {
        hasBag = true;
        foreach (var slot in slotUIs)
            if (slot && slot.index == totalSlotCount) slot.gameObject.SetActive(true);
    }

    /// <summary>结束教学时立即收回额外格子和临时物品，正式饰品记录保持不变</summary>
    public void ReturnTutorialBag()
    {
        if (!GetComponent<TutorialDirector>()) return;
        hasBag = false;
        stored = null;
        RefreshUI();
    }

    /// <summary>索引紧跟道具栏的格子代表背包</summary>
    /// <param name="index">格子索引</param>
    /// <returns>具体格子的内容，空格或无效索引返回空</returns>
    public ItemData At(int index) => index == totalSlotCount && hasBag ? stored :
        index >= 0 && index < totalSlotCount ? slots[index] : null;

    /// <summary>只允许移入空格，物品相同也按实际来源扣除</summary>
    /// <param name="from">原格</param>
    /// <param name="to">目标格</param>
    /// <returns>是否成功移动</returns>
    public bool Move(int from, int to)
    {
        var item = At(from);
        if (!item || to < 0 || to >= totalSlotCount + (hasBag ? 1 : 0) || At(to)) return false;
        if (to == totalSlotCount) stored = item;
        else slots[to] = item;
        RemoveAt(from);
        return true;
    }

    /// <summary>刷新道具栏和背包图标</summary>
    public void RefreshUI()
    {
        foreach (var slot in slotUIs) slot.SetItemImage(At(slot.index));
    }

    /// <summary>地面掉落物优先收进空背包</summary>
    /// <param name="item">掉落物数据</param>
    /// <returns>双满时返回失败以保留掉落物</returns>
    public bool TryPickup(ItemData item)
    {
        if (!item || !GameManager.Instance.isAllowPlayerControl) return false;
        if (!hasBag || stored) return TryAddSpecificItem(item);
        stored = item;
        RefreshUI();
        return true;
    }

    /// <summary>将指定道具放入道具栏的第一个空位</summary>
    /// <param name="item">要发放的道具</param>
    /// <returns>放置是否成功</returns>
    public bool TryAddSpecificItem(ItemData item)
    {
        int empty = slots.IndexOf(null);
        if (!item || empty < 0) return false;
        slots[empty] = item;
        RefreshUI();
        return true;
    }

    /// <summary>从当前地图的候选池取一件道具</summary>
    /// <returns>随机道具</returns>
    public ItemData GetRandomItem()
    {
        int rand = Random.Range(0, allItemPool.Count);  //随机获取物品池相关的ID随机数
        return allItemPool[rand];                       //添加到物品栏
    }

    #endregion
}
