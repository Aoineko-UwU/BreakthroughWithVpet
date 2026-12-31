using System;
using System.Globalization;
using UnityEngine;

/// <summary>
/// 饰品目录
/// - 存档只保留编号，展示与效果共用同一份资源和数值
/// </summary>
public sealed class AccessoryCatalog : ScriptableObject
{
    #region 收藏与数值

    /// <summary>核反应的永久编号</summary>
    public const string Reactor = "nuclear-reaction";
    /// <summary>冰淇淋的永久编号</summary>
    public const string IceCream = "ice-cream";

    /// <summary>
    /// 一件可收藏的饰品
    /// - 未解锁时仅展示轮廓和线索
    /// </summary>
    [Serializable]
    public sealed class Entry
    {
        [Tooltip("存档使用的稳定编号，发布后不要改名")] public string id;
        [Tooltip("名称、效果和线索在词典中的键")] public string title, effect, clue;
        [Tooltip("收藏格、详情和获得演出共用的像素图标")] public Sprite icon;
    }

    [Tooltip("仓库展示顺序，新增饰品时在末尾追加")] public Entry[] items;
    [Tooltip("核反应对敌伤害")] [Min(0)] public float bombDamage = 60;
    [Tooltip("核反应对敌判定半径，单位为世界坐标")] [Min(0)] public float enemyRadius = 3.5f;
    [Tooltip("最后受伤到首次回复的游戏秒数")] [Min(.1f)] public float firstHeal = 6;
    [Tooltip("后续每次回复 1 点的间隔秒数")] [Min(.1f)] public float healInterval = 2;

    private static AccessoryCatalog cached;
    /// <summary>仅在打开仓库或正式出发时加载</summary>
    public static AccessoryCatalog Current
    {
        get
        {
            if (!cached) cached = Resources.Load<AccessoryCatalog>("UI/Accessories");
            return cached;
        }
    }

    /// <summary>按稳定编号查找，缺失时允许旧存档卸下该位置</summary>
    /// <param name="id">饰品编号</param>
    /// <returns>当前版本的配置或空</returns>
    public Entry Find(string id) => Array.Find(items, item => item.id == id);

    /// <summary>将实际数值填入效果文案</summary>
    /// <param name="entry">已拥有的饰品</param>
    /// <returns>可直接展示的效果</returns>
    public string Describe(Entry entry)
    {
        string pattern = GameWords.Get(entry.effect);
        return entry.id switch
        {
            Reactor => string.Format(CultureInfo.InvariantCulture, pattern,
                Item_Block_bomb.BaseDamage, bombDamage, Item_Block_bomb.BaseRadius, enemyRadius),
            IceCream => string.Format(CultureInfo.InvariantCulture, pattern, firstHeal, healInterval),
            _ => pattern
        };
    }

    #endregion
}
