using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 存档回归验证
/// - 只访问独立临时目录，覆盖三档隔离、交易回滚、损坏恢复和旧档清理
/// </summary>
public static class ProgressFileChecks
{
    #region 编辑器验证

    /// <summary>模拟存档状态变化和进程中断，结束后清除本次创建的测试目录</summary>
    [MenuItem("Tools/暮色营地/检查存档读写", false, 201)]
    public static void Run()
    {
        string root = Path.Combine(Path.GetTempPath(), "VpetChecks-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(root, "local", "slots", "1.json");
        int count = 0;
        void Check(bool result, string label)
        {
            if (!result) throw new InvalidOperationException("存档检查失败 " + label);
            ++count;
        }
        ProgressFile Read(int slot = 1) => new(root, "local", slot);
        try
        {
            var a = Read();
            Check(!a.Created && !a.ReadOnly && !File.Exists(path), "读取空档");
            a.Clear();
            Check(!Read().Created, "清空未使用的存档位");
            Check(!a.Create((GameDifficultyLevel)99), "非法难度");
            Check(a.Create(GameDifficultyLevel.Hard) && Read().Difficulty == GameDifficultyLevel.Hard, "困难建档");
            Check(!a.Create(GameDifficultyLevel.Normal), "不可重新建档");
            var snapshot = a.Data;
            snapshot.difficulty = "easy";
            Check(!a.TrySave(a.RevisionId, snapshot) && a.Difficulty == GameDifficultyLevel.Hard, "不可改难度");
            var b = Read(2);
            var c = Read(3);
            Check(b.Create(GameDifficultyLevel.Normal) && c.Create(GameDifficultyLevel.Easy), "其他位置");
            Check(Read(3).Difficulty == GameDifficultyLevel.Easy && Read(2).Difficulty == GameDifficultyLevel.Normal, "难度隔离");
            Check(a.MarkTutorial(false, false) && Read().Data.answered && !a.Data.entered, "跳过教学");
            Check(b.MarkTutorial(true, true) && Read(2).Data.completed && !a.Data.completed && !Read(3).Data.answered, "教学独立");
            Check(!new ProgressFile(root, "123", 1).Created, "账号独立");
            Check(!a.CollectBag("Tutorial") && !a.CollectBag("Forest/1-2"), "仅森林首关");
            snapshot = a.Data;
            snapshot.owned.AddRange(new[] { "first", "second" });
            snapshot.equipped[0] = "first";
            snapshot.equipped[1] = "second";
            snapshot.coins = 100;
            snapshot.level = "Desert/2-1";
            var stale = Read();
            Check(a.TrySave(a.RevisionId, snapshot), "金币与装备同时保存");
            Check(!stale.MarkTutorial(true, true), "旧窗口不能回写");
            Check(a.CollectBag(SceneContent.FirstForest) && Read().Data.equipped[0] == PlayerProgress.Bag, "满位替换第一格");
            Check(a.Data.owned.Contains("first") && a.Data.equipped[1] == "second", "原饰品保留");
            Check(b.CollectBag(SceneContent.FirstForest) && Read(2).Data.equipped[0] == PlayerProgress.Bag, "空位自动装备");
            Check(a.Data.coins == 100 && b.Data.coins == 0 && !c.Data.owned.Contains(PlayerProgress.Bag), "仓库和余额独立");
            snapshot = a.Data;
            snapshot.equipped[0] = "";
            Check(a.TrySave(a.RevisionId, snapshot) && a.CollectBag(SceneContent.FirstForest) &&
                Read().Data.equipped[0] == "" && a.Data.owned.Count == 3, "卸下后不重复装备");
            snapshot.coins = -1;
            Check(!a.TrySave(a.RevisionId, snapshot) && a.Data.coins == 100, "余额下限");
            snapshot = a.Data;
            snapshot.equipped[0] = "second";
            Check(!a.TrySave(a.RevisionId, snapshot), "重复装备");
            snapshot = a.Data;
            snapshot.owned.Clear();
            Check(!a.TrySave(a.RevisionId, snapshot), "拒绝移除收藏");
            snapshot = a.Data;
            snapshot.claimed.Add("first-victory");
            snapshot.supplies.Add("apple");
            snapshot.lastSettlement = "stage-one";
            Check(a.TrySave(a.RevisionId, snapshot) && Read().Data.supplies.Count == 1 &&
                Read().Data.lastSettlement == "stage-one" && Read(2).Data.claimed.Count == 0, "待发商品与奖励记录");
            snapshot.claimed.Add("first-victory");
            Check(!a.TrySave(a.RevisionId, snapshot), "拦截重复领取");
            snapshot.claimed.Clear();
            Check(!a.TrySave(a.RevisionId, snapshot), "已领取记录不可撤销");
            File.WriteAllText(path + ".tmp", "{");
            Check(Read().Level == "Desert/2-1", "临时文件截断");
            File.Delete(path + ".tmp");
            File.Move(path, path + ".tmp");
            Check(Read().RevisionId == a.RevisionId && Read().MarkTutorial(true, false), "中断恢复并再次写入");
            File.WriteAllText(path, "{");
            a = Read();
            Check(a.Created && a.Level == "Desert/2-1", "主档截断回退");
            Check(a.MarkTutorial(true, true) && Read().Data.completed, "恢复后提交");
            File.WriteAllText(path, "{\"version\":99}");
            Check(Read().ReadOnly && !Read().Delete(), "高版本保护");
            File.Copy(Path.Combine(root, "local", "slots", "2.json"), path, true);
            Check(Read().ReadOnly && Read(2).Created, "串位拒绝");
            Read().Clear();
            Check(!Read().Created && Read(2).Created, "单档清空");
            a = Read();
            Check(a.Create(GameDifficultyLevel.Easy), "重新建档");
            var oldId = a.Identity;
            Check(a.Delete() && !Read().Created && !File.Exists(path + ".bak"), "删除标记");
            Check(a.Create(GameDifficultyLevel.Hard) && a.Identity != oldId && !Read().Data.answered, "新档身份");
            var other = new ProgressFile(root, "123", 1);
            Check(other.Create(GameDifficultyLevel.Easy) && Read().Difficulty == GameDifficultyLevel.Hard, "不同账号同号位");
            var isolated = Path.Combine(root, "123", "slots", "1.json");
            File.Copy(path, isolated, true);
            Check(new ProgressFile(root, "123", 1).ReadOnly && !other.Delete(), "拒绝跨账号副本");
            string old = Path.Combine(root, "local", "progress.json");
            File.WriteAllText(old, "{\"version\":2,\"account\":\"local\"}");
            File.WriteAllText(old + ".tmp", "{\"version\":99}");
            File.WriteAllText(old + ".bak", "{\"version\":1,\"entered\":true,\"completed\":false}");
            GameProgress.RemoveLegacyFiles(root, "local");
            Check(!File.Exists(old) && !File.Exists(old + ".bak") && File.Exists(old + ".tmp") && Read().Created, "清理仅限老开发档");
            Directory.CreateDirectory(path + ".writing");
            Check(!a.MarkTutorial(true, false) && !a.Data.entered && !Read().Data.entered, "写入失败回滚");
            bool rejected = false;
            try { new ProgressFile(root, "../local", 1); }
            catch (ArgumentException) { rejected = true; }
            Check(rejected, "非法账号");
            rejected = false;
            try { Read(4); }
            catch (ArgumentOutOfRangeException) { rejected = true; }
            Check(rejected, "非法位置");
            Debug.Log($"存档检查通过 {count} 项");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    #endregion
}
