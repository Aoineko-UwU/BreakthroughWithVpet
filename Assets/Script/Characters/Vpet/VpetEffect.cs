using System;
using System.Collections.Generic;

#region 属性和来源

/// <summary>
/// 桌宠增益属性
/// - 为运动、攻击与生命结算提供独立的数值通道
/// </summary>
public enum VpetStat
{
    /// <summary>移动驱动力</summary>
    Speed,
    /// <summary>普通攻击伤害</summary>
    Damage,
    /// <summary>普通攻击间隔</summary>
    Cooldown,
    /// <summary>受击外力</summary>
    Knockback,
    /// <summary>生命恢复量</summary>
    Recovery,
    /// <summary>无敌来源数量</summary>
    Protection,
    /// <summary>下一次命中的伤害倍率</summary>
    OnePunch
}

/// <summary>
/// 增益来源
/// - 同源刷新持续时间，独立来源分别到期
/// </summary>
public enum EffectSource
{
    /// <summary>当前难度</summary>
    Difficulty,
    /// <summary>食物奖励</summary>
    Food,
    /// <summary>受击后的保护时间</summary>
    Hurt,
    /// <summary>跳舞期间的保护</summary>
    Dance
}

#endregion

/// <summary>
/// 桌宠增益集合
/// - 按来源和属性保存修正，统一执行到期回收及属性变化通知
/// </summary>
public sealed class VpetEffect
{
    #region 增益记录

    /// <summary>
    /// 一项属性修正
    /// - 保存本次效果的来源、加算值、乘算值和剩余秒数
    /// </summary>
    private struct BuffInstance
    {
        /// <summary>受影响的属性</summary>
        public VpetStat stat;
        /// <summary>提供这项修正的来源</summary>
        public EffectSource source;
        /// <summary>先加到基础值上的数值</summary>
        public float add;
        /// <summary>最后应用的倍率</summary>
        public float factor;
        /// <summary>剩余游戏秒数，无穷大表示手动移除</summary>
        public float remaining;
    }

    /// <summary>当前生效的修正，按添加顺序保存</summary>
    private readonly List<BuffInstance> active = new(8);
    /// <summary>增益被设置、消耗或到期时通知表现层</summary>
    public event Action<VpetStat> OnStatChanged;
    /// <summary>行走和飘落状态读取的驱动力倍率</summary>
    public float SpeedForceMultiplier => Value(VpetStat.Speed);

    #endregion

    #region 聚合与过期

    /// <summary>按属性合计固定增量，再乘以各来源的倍率</summary>
    /// <param name="stat">待查询的属性</param>
    /// <param name="baseValue">未应用增益时的值</param>
    /// <returns>当前生效的结果</returns>
    public float Value(VpetStat stat, float baseValue = 1)
    {
        float factor = 1;
        foreach (var entry in active)
        {
            if (entry.stat != stat) continue;
            baseValue += entry.add;
            factor *= entry.factor;
        }
        return baseValue * factor;
    }

    /// <summary>同一来源重复提供同一种效果时覆盖旧数值并刷新时间</summary>
    /// <param name="stat">目标属性</param>
    /// <param name="source">效果来源</param>
    /// <param name="factor">乘算倍率</param>
    /// <param name="seconds">限时秒数，省略时持续到主动取消</param>
    /// <param name="add">固定增量</param>
    public void Set(VpetStat stat, EffectSource source, float factor = 1,
        float seconds = float.PositiveInfinity, float add = 0)
    {
        var entry = new BuffInstance { stat = stat, source = source, factor = factor, remaining = seconds, add = add };
        int i = Find(stat, source);
        if (i < 0) active.Add(entry);
        else active[i] = entry;
        OnStatChanged?.Invoke(stat);
    }

    /// <summary>只取消匹配来源的效果，保留其他保护来源</summary>
    /// <param name="stat">目标属性</param>
    /// <param name="source">要移除的来源</param>
    /// <returns>是否实际移除了效果</returns>
    public bool Remove(VpetStat stat, EffectSource source)
    {
        int index = Find(stat, source);
        if (index < 0) return false;
        active.RemoveAt(index);
        OnStatChanged?.Invoke(stat);
        return true;
    }

    /// <summary>查找同一属性和来源的唯一记录</summary>
    /// <param name="stat">属性</param>
    /// <param name="source">来源</param>
    /// <returns>记录索引，未找到时为负一</returns>
    private int Find(VpetStat stat, EffectSource source)
    {
        for (int i = 0; i < active.Count; i++)
            if (active[i].stat == stat && active[i].source == source) return i;
        return -1;
    }

    /// <summary>推进游戏时钟，暂停时冻结剩余时间</summary>
    /// <param name="deltaTime">经时间缩放的帧间隔，单位为秒</param>
    public void Tick(float deltaTime)
    {
        if (deltaTime <= 0) return;
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var entry = active[i];
            if (float.IsPositiveInfinity(entry.remaining)) continue;
            entry.remaining -= deltaTime;
            if (entry.remaining > 0) active[i] = entry;
            else
            {
                active.RemoveAt(i);
                OnStatChanged?.Invoke(entry.stat);
            }
        }
    }

    #endregion
}
