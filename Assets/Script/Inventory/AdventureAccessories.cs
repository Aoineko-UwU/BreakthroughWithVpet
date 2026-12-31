using System;
using UnityEngine;

/// <summary>
/// 本局饰品效果
/// - 每次进入正式关卡从装备栏取快照。教学不绑定任何正式饰品
/// </summary>
public sealed class AdventureAccessories
{
    #region 装备和生效范围

    private readonly AccessoryCatalog config;
    private readonly ProgressFile file;
    private double elapsed;
    private bool waiting;
    /// <summary>本局是否有额外储物格</summary>
    public bool Bag { get; private set; }
    /// <summary>本局放置的炸弹是否增强</summary>
    public bool Reactor { get; private set; }
    /// <summary>本局是否有持续恢复效果</summary>
    public bool IceCream { get; private set; }

    /// <summary>教学或直接试跑没有存档时不读取正式配置</summary>
    /// <param name="source">正式冒险所属存档，教学传空</param>
    public AdventureAccessories(ProgressFile source)
    {
        if (source == null || !source.Created) return;
        file = source;
        config = AccessoryCatalog.Current;
        Refresh();
    }

    /// <summary>只在正式出发和关内首次领取后变更，移除已被换下的效果</summary>
    private void Refresh()
    {
        var worn = file.Data.equipped;
        Bag = worn.Contains(PlayerProgress.Bag);
        Reactor = worn.Contains(AccessoryCatalog.Reactor);
        IceCream = worn.Contains(AccessoryCatalog.IceCream);
        if (!IceCream) waiting = false;
    }

    /// <summary>同步正式首关的自动装备，不跨存档也不重复发放</summary>
    /// <param name="level">实际关卡编号</param>
    /// <returns>首次领取已写入并在本局生效</returns>
    public bool ClaimBag(string level)
    {
        if (file == null || file.Data.owned.Contains(PlayerProgress.Bag) || !file.CollectBag(level)) return false;
        Refresh();
        return Bag;
    }

    /// <summary>只改变对敌数值，保留原有炸地形、连锁和推力范围</summary>
    public float Damage => Reactor ? config.bombDamage : Item_Block_bomb.BaseDamage;
    /// <summary>伤害敌人的判定距离，单位为世界坐标</summary>
    public float Radius => Reactor ? config.enemyRadius : Item_Block_bomb.BaseRadius;

    #endregion

    #region 冰淇淋

    /// <summary>只在实际扣血后重新计时，免伤与主动攻击均不调用</summary>
    public void Hurt()
    {
        if (!IceCream) return;
        elapsed = -config.firstHeal;
        waiting = true;
    }

    /// <summary>到达等待时间立刻回复，保留长帧余量，到满血或死亡即停</summary>
    /// <param name="seconds">实际推进的游戏秒数，暂停传零</param>
    /// <param name="missing">缺失生命，死亡或满血传零</param>
    /// <returns>本次应回复的实际生命量，不再乘难度倍率</returns>
    public float Tick(float seconds, float missing)
    {
        if (!waiting) return 0;
        if (missing <= 0) waiting = false;
        if (!waiting || seconds <= 0) return 0;
        elapsed += seconds;
        if (elapsed < -0.000001) return 0;
        double interval = Math.Max(.1, config.healInterval);
        int steps = 1 + (int)Math.Floor((elapsed + .000001) / interval);
        elapsed -= steps * interval;
        if (steps >= missing) waiting = false;
        return Mathf.Min(missing, steps);
    }

    #endregion
}
