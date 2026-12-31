using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 饰品试装
/// - 仅在编辑器运行，试装存档位于临时目录，退出 Play 后还原正常入口
/// </summary>
[InitializeOnLoad]
public static class AccessoryStudio
{
    #region 临时档

    private const string SessionKey = "Camp.IsolatedProgress";
    private const string Trial = "AccessoryStudio";
    private const string Menu = "Tools/暮色营地/饰品/试装（临时存档）";
    private static string Root => Path.Combine(Application.temporaryCachePath, "CampChecks", Trial);

    /// <summary>域重载后重新登记退出回调，异常中止也不带入下一次正常运行</summary>
    static AccessoryStudio()
    {
        EditorApplication.playModeStateChanged += StateChanged;
        if (!EditorApplication.isPlayingOrWillChangePlaymode && SessionState.GetString(SessionKey, "") == Trial)
            Cleanup();
    }

    /// <summary>仅在主菜单编辑模式启动试装</summary>
    /// <returns>没有正在进行的 Play 或其他隔离测试</returns>
    [MenuItem(Menu, true)]
    public static bool CanStart() => !EditorApplication.isPlayingOrWillChangePlaymode &&
        !EditorApplication.isCompiling && SceneManager.GetActiveScene().name == SceneContent.Menu &&
        SessionState.GetString(SessionKey, "") == "";

    /// <summary>准备三个独立样例，第一档全收集，第二档仅背包，第三档未收集</summary>
    [MenuItem(Menu)]
    public static void StartTrial()
    {
        if (!CanStart()) return;
        Cleanup();
        try
        {
            for (int n = 1; n <= 3; ++n)
            {
                var save = new ProgressFile(Root, "local", n);
                if (!save.Create(GameDifficultyLevel.Normal) ||
                    n <= 2 && !save.CollectBag(SceneContent.FirstForest) ||
                    n == 1 && (!save.UnlockAccessory(AccessoryCatalog.Reactor) ||
                               !save.UnlockAccessory(AccessoryCatalog.IceCream)))
                    throw new IOException("无法创建饰品试装档");
            }
            SessionState.SetString(SessionKey, Trial);
            Debug.Log("试装档 1 全收集，2 仅背包，3 无收藏。退出 Play 自动清空试装进度");
            EditorApplication.isPlaying = true;
        }
        catch
        {
            Cleanup();
            throw;
        }
    }

    /// <summary>只回收自己创建的临时记录</summary>
    /// <param name="state">编辑器运行状态</param>
    private static void StateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetString(SessionKey, "") == Trial)
            Cleanup();
    }

    /// <summary>只删除试装目录内固定位置的临时文件和试装用偏好键</summary>
    private static void Cleanup()
    {
        if (SessionState.GetString(SessionKey, "") == Trial)
        {
            SessionState.EraseString(SessionKey);
            GameProgress.EndEditorTrial();
        }
        PlayerPrefs.DeleteKey("SaveSlot.local." + Trial);
        PlayerPrefs.Save();
        for (int n = 1; n <= 3; ++n) new ProgressFile(Root, "local", n).Clear();
    }

    #endregion

    #region 饰品规则检查

    /// <summary>在隔离目录测试永久收藏、换装、装备对局效果和教学隔离</summary>
    [MenuItem("Tools/暮色营地/饰品/检查饰品效果")]
    public static void CheckEffects()
    {
        string root = Path.Combine(Path.GetTempPath(), "AccessoryTests-" + Guid.NewGuid().ToString("N"));
        int count = 0;
        void Check(bool result, string message)
        {
            if (!result) throw new InvalidOperationException("饰品检查失败 " + message);
            ++count;
        }
        var one = new ProgressFile(root, "local", 1);
        var two = new ProgressFile(root, "local", 2);
        const string bomb = AccessoryCatalog.Reactor, ice = AccessoryCatalog.IceCream;
        try
        {
            var catalog = AccessoryCatalog.Current;
            Check(catalog && catalog.items.Length >= 3, "饰品目录");
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var item in catalog.items)
                Check(ids.Add(item.id) && item.icon && GameWords.Get(item.title) != item.title &&
                    catalog.Describe(item) != item.effect && GameWords.Get(item.clue) != item.clue, item.id);
            Check(one.Create(GameDifficultyLevel.Hard) && two.Create(GameDifficultyLevel.Easy), "建档");
            Check(one.Data.owned.Count == 0 && !one.ChangeAccessory(one.RevisionId, 0, bomb), "未获得不能装备");
            Check(!one.UnlockAccessory(PlayerProgress.Bag) && !one.UnlockAccessory("unknown"), "未授权发放");
            Check(one.UnlockAccessory(bomb) && !one.UnlockAccessory(bomb) && one.UnlockAccessory(ice), "收藏唯一");
            string old = one.RevisionId;
            Check(one.ChangeAccessory(old, 0, bomb) && !one.ChangeAccessory(old, 1, ice), "拒绝过期");
            Check(!one.ChangeAccessory(one.RevisionId, 1, bomb) && !one.ChangeAccessory(one.RevisionId, 2, ice), "重复及越界");
            Check(one.ChangeAccessory(one.RevisionId, 1, ice), "第二格");
            var run = new AdventureAccessories(one);
            Check(run.Reactor && run.IceCream && !run.Bag && run.Damage == 60 && run.Radius == 3.5f, "核反应数值");
            Check(run.Tick(12, 10) == 0, "受伤前不回复");
            run.Hurt();
            Check(run.Tick(5.9f, 10) == 0 && run.Tick(0, 10) == 0 && run.Tick(.1f, 10) == 1, "第六秒及暂停");
            Check(run.Tick(2, 9) == 1 && run.Tick(2, 8) == 1, "第八秒与第十秒");
            run.Hurt();
            Check(run.Tick(5, 8) == 0, "等待回复");
            run.Hurt();
            Check(run.Tick(5, 8) == 0 && run.Tick(1, 8) == 1, "受伤重计");
            Check(run.Tick(6, 2) == 2 && run.Tick(2, 9) == 0, "长帧上限和满血停止");
            foreach (int fps in new[] { 30, 60, 90, 120, 144 })
            {
                run.Hurt();
                float healed = 0;
                for (int i = 1; i <= fps * 10; ++i)
                {
                    float step = run.Tick(1f / fps, 10);
                    if (step > 0 && i != 6 * fps && i != 8 * fps && i != 10 * fps)
                        throw new InvalidOperationException("时序错误 " + fps + " / " + i);
                    healed += step;
                }
                Check(healed == 3, "帧率 " + fps);
            }
            Check(!run.ClaimBag("Forest/1-2") && run.ClaimBag(SceneContent.FirstForest) &&
                !run.ClaimBag(SceneContent.FirstForest) && !run.Reactor && run.Bag && run.IceCream, "满位自动替换");
            Check(run.Damage == 40 && run.Radius == 2.5f && one.Data.owned.Count == 3, "移除旧效果保留收藏");
            Check(one.ChangeAccessory(one.RevisionId, 0, "") && one.ChangeAccessory(one.RevisionId, 1, bomb), "卸下与替换");
            var again = new AdventureAccessories(new ProgressFile(root, "local", 1));
            Check(again.Reactor && !again.Bag && !again.IceCream && !again.ClaimBag(SceneContent.FirstForest), "重载与不重复发放");
            again.Hurt();
            Check(again.Tick(9, 10) == 0 && two.Data.owned.Count == 0, "卸下停效和跨档隔离");
            var lesson = new AdventureAccessories(null);
            Check(!lesson.IceCream && !lesson.Bag && !lesson.Reactor && !lesson.ClaimBag(SceneContent.FirstForest), "教学隔离");
            Debug.Log($"饰品检查通过 {count} 项");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    #endregion
}
