/// <summary>
/// 新手教学进度
/// - 分开记录进入和通关，教学道具只存在于本局
/// </summary>
public static class TutorialProgress
{
    #region 教学记录

    /// <summary>独立教学场景名</summary>
    public const string SceneName = "2_Tutorial";
    /// <summary>真正进入教学后才取消推荐</summary>
    public const string Visit = "Tutorial.Entered";
    /// <summary>到达终点旗的记录</summary>
    public const string Finish = "Tutorial.Completed";
    /// <summary>玩家是否进过教学</summary>
    public static bool Entered => GameProgress.Current.Data.entered;

    /// <summary>首次到达里程碑时落盘</summary>
    /// <param name="key">进入或完成标记</param>
    public static void Mark(string key)
    {
        var save = GameProgress.Current;
        if (key != Visit && key != Finish) return;
        if (key == Visit ? save.Data.entered : save.Data.completed) return;
        save.Data.entered = true;
        if (key == Finish) save.Data.completed = true;
        save.Save();
    }

    #endregion
}
