/// <summary>
/// 新手教学进度
/// - 分开记录进入和通关，教学道具只存在于本局
/// </summary>
public static class TutorialProgress
{
    #region 教学记录

    /// <summary>独立教学场景名</summary>
    public const string SceneName = "2_Tutorial";
    /// <summary>教学加载完成后记录进入，也用于识别旧教学键</summary>
    public const string Visit = "Tutorial.Entered";
    /// <summary>到达终点旗的记录</summary>
    public const string Finish = "Tutorial.Completed";

    /// <summary>首次到达里程碑时落盘</summary>
    /// <param name="key">进入或完成标记</param>
    public static void Mark(string key)
    {
        var save = GameProgress.Current;
        if (key != Visit && key != Finish) return;
        // 直接在编辑器试跑教学不应替玩家建档。
        if (save.Created && !save.MarkTutorial(true, key == Finish))
            UnityEngine.Debug.LogWarning("教学进度未保存");
    }

    #endregion
}
