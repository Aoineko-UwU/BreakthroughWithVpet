using UnityEngine;

/// <summary>
/// 游戏难度枚举
/// - 定义简单、普通与困难三个难度等级。
/// </summary>
public enum GameDifficultyLevel
{
    /// <summary>简单难度，编号为 0。</summary>
    Easy,

    /// <summary>普通难度，编号为 1。</summary>
    Normal,

    /// <summary>困难难度，编号为 2。</summary>
    Hard
}

/// <summary>
/// 游戏难度管理类
/// - 跨场景保存当前难度，供各系统初始化参数时读取。
/// </summary>
public class GameDifficultySystem : Singleton<GameDifficultySystem>
{
    #region 难度状态与设置

    [Tooltip("简单难度的战斗、道具和环境数值配置。")]
    [SerializeField] private GameDifficultyConfig easyConfig;

    [Tooltip("普通难度的战斗、道具和环境数值配置。")]
    [SerializeField] private GameDifficultyConfig normalConfig;

    [Tooltip("困难难度的战斗、道具和环境数值配置。")]
    [SerializeField] private GameDifficultyConfig hardConfig;

    /// <summary>空位预览普通难度，正式难度来自已提交的当前档。</summary>
    public GameDifficultyLevel CurrentDifficulty => GameProgress.Current.Difficulty;

    /// <summary>当前难度对应的数值配置；场景未绑定配置时抛出明确错误。</summary>
    public GameDifficultyConfig CurrentConfig => ConfigFor(
        UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == TutorialProgress.SceneName
            ? GameDifficultyLevel.Normal : CurrentDifficulty);

    /// <summary>读取候选档位的真实数值，供玩家确认前比较，不改变已选难度</summary>
    /// <param name="level">要预览的档位</param>
    /// <returns>对应的游戏配置</returns>
    public GameDifficultyConfig ConfigFor(GameDifficultyLevel level)
    {
        var config = level switch
        {
            GameDifficultyLevel.Easy => easyConfig,
            GameDifficultyLevel.Normal => normalConfig,
            GameDifficultyLevel.Hard => hardConfig,
            _ => throw new System.ArgumentOutOfRangeException(nameof(level), level, "未知的游戏难度。")
        };
        if (!config) throw new System.InvalidOperationException($"难度 {level} 未绑定 GameDifficultyConfig。");
        return config;
    }

    /// <summary>是否在切换场景时保留当前单例对象。</summary>
    protected override bool PersistAcrossScenes => true;

    #endregion
}
