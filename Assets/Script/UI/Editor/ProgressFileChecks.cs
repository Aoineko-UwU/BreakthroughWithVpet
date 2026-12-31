using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 存档回归验证
/// - 在独立临时目录演练迁移、中断、恢复及账号隔离，全程不访问玩家存档
/// </summary>
public static class ProgressFileChecks
{
    #region 编辑器验证

    /// <summary>验证跨版本及损坏恢复，退出时仅清理本次创建的临时目录</summary>
    [MenuItem("Tools/暮色营地/检查存档读写", false, 201)]
    public static void Run()
    {
        string root = Path.Combine(Path.GetTempPath(), "VpetChecks-" + Guid.NewGuid().ToString("N"));
        string primary = Path.Combine(root, "local", "progress.json");
        int count = 0;
        void Check(bool result, string label)
        {
            if (!result) throw new InvalidOperationException("存档检查失败 " + label);
            count++;
        }

        try
        {
            var local = new ProgressFile(root, "local");
            var second = new ProgressFile(root, "123");
            Check(local.ImportTutorial(false, true), "迁移旧教学记录");
            local = new ProgressFile(root, "local");
            Check(local.Data.entered && local.Data.completed, "完成隐含进入");
            Check(!second.ImportTutorial(true, true) && !second.Data.entered, "账号隔离");
            Check(!local.CollectBag("Tutorial") && !local.CollectBag("Forest/1-2") && !local.Data.smallBag, "禁止错误发放");
            Check(local.CollectBag(SceneContent.FirstForest) && new ProgressFile(root, "local").Data.smallBag, "永久小背包");
            local.Data.level = "Desert/2-1";
            Check(local.Save() && SceneContent.ThemeOf(new ProgressFile(root, "local").Data.level) == "Desert", "进度主题");
            string complete = File.ReadAllText(primary);
            File.WriteAllText(primary + ".tmp", complete.Substring(0, complete.Length / 2));
            Check(new ProgressFile(root, "local").Data.level == "Desert/2-1", "临时文件写入中断");
            File.Copy(primary, primary + ".tmp", true);
            File.Copy(primary + ".bak", primary, true);
            Check(new ProgressFile(root, "local").Data.level == "Desert/2-1", "写完尚未替换");
            File.Move(primary, primary + ".tmp");
            Check(new ProgressFile(root, "local").Data.level == "Desert/2-1", "主文件轮转中断");
            local = new ProgressFile(root, "local");
            Check(local.Save(), "建立备份");
            File.WriteAllText(primary, File.ReadAllText(primary).Replace("Desert", "Winter"));
            Check(new ProgressFile(root, "local").Data.level == "Desert/2-1", "正文损坏后回退");
            File.WriteAllText(primary, "{");
            Check(new ProgressFile(root, "local").Data.smallBag, "主文件截断");
            Check(second.Save(), "第二个账号写入");
            string other = Path.Combine(root, "123", "progress.json");
            File.Copy(primary, other, true);
            Check(new ProgressFile(root, "123").ReadOnly && !new ProgressFile(root, "123").Data.smallBag, "异账号文件");
            local.Clear();
            Check(!File.Exists(primary) && !File.Exists(primary + ".bak") && File.Exists(other), "定向清理");
            File.WriteAllText(primary, "{\"version\":1,\"entered\":true,\"completed\":false}");
            local = new ProgressFile(root, "local");
            Check(local.Data.entered && !local.Data.completed && File.ReadAllText(primary).Contains("\"version\":2"), "版本升级");
            File.WriteAllText(primary, "{\"version\":99}");
            local = new ProgressFile(root, "local");
            Check(local.ReadOnly && !local.Save() && File.ReadAllText(primary) == "{\"version\":99}", "未来版本保护");
            bool refused = false;
            try { new ProgressFile(root, "../local"); }
            catch (ArgumentException) { refused = true; }
            Check(refused, "非法账号");
            Debug.Log($"存档检查通过 {count} 项");
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    #endregion
}
