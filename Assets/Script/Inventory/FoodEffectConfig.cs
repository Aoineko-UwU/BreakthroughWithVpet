using UnityEngine;

#region 进食效果配置

/// <summary>
/// 食物行为
/// - 将效果类型和道具编号分离，枚举值对应已有的序列化配置
/// </summary>
public enum FoodAction
{
    /// <summary>按难度倍率恢复生命</summary>
    Heal = 0,
    /// <summary>开始睡眠</summary>
    Sleep = 1,
    /// <summary>强化下一次普通攻击</summary>
    OnePunch = 2,
    /// <summary>临时提高攻击伤害，降低冷却并免疫击退</summary>
    Attack = 3,
    /// <summary>临时提高水平驱动力</summary>
    Speed = 4,
    /// <summary>经生命系统结算一次伤害</summary>
    Damage = 5,
    /// <summary>尝试移动到附近可站立的位置</summary>
    Teleport = 6,
    /// <summary>在桌宠位置触发炸弹</summary>
    Bomb = 7
}

/// <summary>
/// 食物效果条目
/// - 由每份 ItemData 内嵌保存一次进食可触发的结果和相对概率
/// </summary>
[System.Serializable]
public sealed class FoodEffectConfig
{
    [Tooltip("抽中后执行的效果")]
    public FoodAction action;
    [Min(0), Tooltip("相对抽取权重，零表示禁用")]
    public float weight = 1;
    [Min(0), Tooltip("生命变化量、伤害或速度倍率、瞬移半径，按效果类型使用")]
    public float amount = 1;
    [Min(.01f), Tooltip("临时攻击效果的冷却倍率")]
    public float cooldown = 1;
    [Min(.01f), Tooltip("限时增益持续的游戏秒数")]
    public float seconds = 12;

    /// <summary>忽略空项与零权重。单一效果无需消耗随机序列。</summary>
    /// <param name="options">道具配置中的可选效果</param>
    /// <returns>抽中的条目，没有可用项时为空</returns>
    public static FoodEffectConfig Draw(FoodEffectConfig[] options)
    {
        if (options == null) return null;
        float total = 0;
        int count = 0;
        FoodEffectConfig last = null;
        foreach (var entry in options)
        {
            if (entry == null || entry.weight <= 0) continue;
            last = entry;
            total += entry.weight;
            count++;
        }
        if (count < 2) return last;
        float roll = Random.Range(0f, total);
        foreach (var entry in options)
        {
            if (entry == null || entry.weight <= 0) continue;
            roll -= entry.weight;
            if (roll <= 0) return entry;
        }
        return last;
    }
}

#endregion
