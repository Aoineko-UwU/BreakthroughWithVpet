using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 单个存档的永久数据
/// - 不保存本局背包内容、演出、设备设置或临时战斗状态。编号与显示名分离
/// </summary>
[Serializable]
public sealed class PlayerProgress
{
    #region 档位、教学与冒险

    /// <summary>未建档时为空。建档后不允许改成其他难度</summary>
    public string difficulty = "";
    /// <summary>是否已答复首次询问、真正进入、到达教学终点</summary>
    public bool answered, entered, completed;
    /// <summary>决定营地远景的最近正式关卡</summary>
    public string level = "";
    /// <summary>已游玩、已通关的稳定关卡编号</summary>
    public List<string> played = new(), cleared = new();

    #endregion

    #region 收藏、装备和营地余额

    /// <summary>小背包的固定编号</summary>
    public const string Bag = "small-bag";
    /// <summary>营地已结算余额，不包含本次冒险收益</summary>
    public long coins;
    /// <summary>已解锁的饰品和按位置排列的装备，空字符串表示空位</summary>
    public List<string> owned = new(), equipped = new() { "", "" };
    /// <summary>待带入冒险的商品和已领取奖励编号</summary>
    public List<string> supplies = new(), claimed = new();
    /// <summary>最近一次正式结算编号</summary>
    public string lastSettlement = "";

    /// <summary>把固定难度转换为稳定的存档标识</summary>
    /// <param name="value">运行期难度</param>
    /// <returns>未知难度返回空值，阻止建档</returns>
    public static string DifficultyId(GameDifficultyLevel value) => value switch
    {
        GameDifficultyLevel.Easy => "easy",
        GameDifficultyLevel.Normal => "normal",
        GameDifficultyLevel.Hard => "hard",
        _ => ""
    };

    /// <summary>空档的建档面板默认选中普通</summary>
    public GameDifficultyLevel Difficulty => difficulty switch
    {
        "easy" => GameDifficultyLevel.Easy,
        "hard" => GameDifficultyLevel.Hard,
        _ => GameDifficultyLevel.Normal
    };

    /// <summary>检查落盘数据，未知饰品编号保留以便后续版本读取</summary>
    /// <returns>装备、金币、难度和教学状态一致</returns>
    internal bool Valid()
    {
        if (difficulty != DifficultyId(Difficulty) || coins < 0 || completed && !entered || entered && !answered ||
            level == null || owned == null || equipped == null || equipped.Count < 2 || supplies == null ||
            played == null || cleared == null || claimed == null) return false;
        if (!Unique(owned) || !Unique(played) || !Unique(cleared) || !Unique(claimed) ||
            supplies.Exists(string.IsNullOrWhiteSpace) || lastSettlement == null) return false;
        var available = new HashSet<string>(owned);
        foreach (var item in equipped)
            if (item != "" && !available.Remove(item)) return false;
        return true;
    }

    /// <summary>永久解锁和领取记录使用非空且不重复的稳定编号</summary>
    /// <param name="ids">待校验的编号集合</param>
    /// <returns>没有缺失或重复编号</returns>
    private static bool Unique(List<string> ids) =>
        !ids.Exists(string.IsNullOrWhiteSpace) && new HashSet<string>(ids).Count == ids.Count;

    /// <summary>取得独立副本，避免保存失败时提前更改当前档案</summary>
    /// <returns>深拷贝的正文</returns>
    internal PlayerProgress Copy() => JsonUtility.FromJson<PlayerProgress>(JsonUtility.ToJson(this));

    #endregion
}
