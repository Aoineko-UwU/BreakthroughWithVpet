using System;
using System.IO;
using UnityEngine;

/// <summary>
/// 当前账号和存档位
/// - 最近选择按设备记忆，正式数据按账号与位置隔离。设置仍由原来的设置系统管理
/// </summary>
public static class GameProgress
{
    #region 本机与平台账号

    private static ProgressFile current;
    /// <summary>本次冒险的编号。正式局重新开始时更新，重生时沿用</summary>
    public static string AdventureId { get; private set; }
    /// <summary>只在场景重载期间保留一次。结束进程后不留下重生坐标</summary>
    private static (ProgressFile file, string run, string level, Vector2 point, int order)? checkpoint;
    private static readonly string[] OldKeys = { "isRestart", "respawnX", "respawnY", "respawnOrder" };

    /// <summary>运行时默认离线账号，平台可在菜单预热前选择自己的账号</summary>
    public static ProgressFile Current
    {
        get
        {
            if (current == null) SelectAccount("local");
            return current;
        }
    }

    /// <summary>编辑器隔离回归使用临时文件与独立偏好键，构建版不包含测试入口</summary>
    private static string Isolation
    {
        get
        {
#if UNITY_EDITOR
            if (Application.isPlaying)
                return UnityEditor.SessionState.GetString("Camp.IsolatedProgress", "");
#endif
            return "";
        }
    }

    private static string Root => Isolation == "" ? Path.Combine(Application.persistentDataPath, "Saves") :
        Path.Combine(Application.temporaryCachePath, "CampChecks", Isolation);
    /// <summary>最近选择只在本机与当前账号内共用</summary>
    /// <param name="user">本机或平台账号</param>
    /// <returns>设备偏好键</returns>
    private static string LastSlotKey(string user) => "SaveSlot." + user + (Isolation == "" ? "" : "." + Isolation);

    /// <summary>禁用域重载时也要清理上一次的档位及冒险标记</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        current = null;
        AdventureId = null;
        checkpoint = null;
    }

    /// <summary>选择账号，在场景和主题资源预热前处理旧版固定键</summary>
    /// <param name="user">本机 local 或十进制平台账号</param>
    public static void SelectAccount(string user)
    {
        ProgressFile.ValidateAccount(user);
        if (Isolation == "") RemoveLegacy(user);
        int last = PlayerPrefs.GetInt(LastSlotKey(user), 1);
        current = new ProgressFile(Root, user, last is >= 1 and <= ProgressFile.SlotCount ? last : 1);
        AdventureId = null;
        checkpoint = null;
    }

    /// <summary>读取存档摘要，不切换当前位</summary>
    /// <param name="slot">位置 1 至 3</param>
    /// <returns>用于换档或删除确认的快照</returns>
    public static ProgressFile Preview(int slot) => new(Root, Current.Account, slot);

    /// <summary>仅在目标资源就绪后选择，拒绝旧窗口或预热期间已变化的档案</summary>
    /// <param name="requested">标题选择的目标存档</param>
    /// <returns>切换已完成</returns>
    public static bool SelectSlot(ProgressFile requested)
    {
        if (requested == null || requested.ReadOnly || requested.Account != Current.Account) return false;
        var latest = Preview(requested.Slot);
        if (latest.ReadOnly || latest.RevisionId != requested.RevisionId) return false;
        current = latest;
        AdventureId = null;
        checkpoint = null;
        PlayerPrefs.SetInt(LastSlotKey(current.Account), current.Slot);
        PlayerPrefs.Save();
        return true;
    }

    /// <summary>正式出发时建立本次冒险标记，重生复用此编号</summary>
    public static void BeginAdventure()
    {
        checkpoint = null;
        AdventureId = Guid.NewGuid().ToString("N");
    }

    /// <summary>当前关卡仅由场景资源清单指定，教学与正式冒险不互通</summary>
    private static string ActiveLevel => AddressableManager.Instance?.Active?.Level ?? Current.Level;

    /// <summary>暂存一次复活所需的信息，绑定当前账号的具体存档实例</summary>
    /// <param name="point">重生位置</param>
    /// <param name="order">重生点优先级</param>
    public static void RememberRespawn(Vector2 point, int order)
    {
        var file = Current;
        if (AdventureId == null) BeginAdventure();
        checkpoint = (file, AdventureId, ActiveLevel, point, order);
    }

    /// <summary>重载原关时只允许消费一次，进入其他关卡时丢弃</summary>
    /// <param name="point">重生位置</param>
    /// <param name="order">重生点优先级</param>
    /// <returns>确实属于同一次冒险</returns>
    public static bool TakeRespawn(out Vector2 point, out int order)
    {
        point = default;
        order = -1;
        if (!checkpoint.HasValue) return false;
        var saved = checkpoint.Value;
        checkpoint = null;
        if (saved.file != Current || saved.run != AdventureId || saved.level != ActiveLevel) return false;
        point = saved.point;
        order = saved.order;
        return true;
    }

    #endregion

    #region 旧开发档和编辑器清理

    /// <summary>
    /// 已淘汰的开发档头部
    /// - 仅识别历史格式，不解析或迁移其正文
    /// </summary>
    [Serializable]
    private sealed class Legacy
    {
        public int version = 0;
        public string account = null;
    }

    /// <summary>清除明确属于老开发版本的进度和一次性键，保护其他账号与未知格式</summary>
    /// <param name="user">已核对的账号</param>
    private static void RemoveLegacy(string user)
    {
        RemoveLegacyFiles(Root, user);
        if (user == "local")
        {
            PlayerPrefs.DeleteKey(TutorialProgress.Visit);
            PlayerPrefs.DeleteKey(TutorialProgress.Finish);
        }
        foreach (string key in OldKeys) PlayerPrefs.DeleteKey(user == "local" ? key : user + "." + key);
        PlayerPrefs.Save();
    }

    /// <summary>只检查固定的三个旧文件名，供隔离目录测试同一清理逻辑</summary>
    /// <param name="root">存档根目录</param>
    /// <param name="user">账号标识</param>
    public static void RemoveLegacyFiles(string root, string user)
    {
        ProgressFile.ValidateAccount(user);
        foreach (var suffix in new[] { "", ".bak", ".tmp" })
        {
            string old = Path.Combine(root, user, "progress.json" + suffix);
            if (!File.Exists(old)) continue;
            try
            {
                string json = File.ReadAllText(old);
                var header = JsonUtility.FromJson<Legacy>(json);
                if (header == null) continue;
                if ((header.version == 1 && user == "local" && string.IsNullOrEmpty(header.account)
                     && json.Contains("\"entered\"") && json.Contains("\"completed\"")) ||
                    (header.version == 2 && header.account == user)) File.Delete(old);
            }
            catch (Exception e) when (e is ArgumentException || e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("无法清理旧开发档 " + e.Message);
            }
        }
    }

#if UNITY_EDITOR
    /// <summary>结束试装时丢弃临时引用，下一次访问才按本机最近选择读档</summary>
    public static void EndEditorTrial()
    {
        if (!Application.isPlaying) Reset();
    }

    /// <summary>编辑器清除当前账号所有位置及最近选择，不影响设备偏好</summary>
    public static void ClearAllSlots()
    {
        string user = Current.Account;
        for (int i = 1; i <= ProgressFile.SlotCount; ++i) Preview(i).Clear();
        PlayerPrefs.DeleteKey(LastSlotKey(user));
        PlayerPrefs.Save();
        SelectAccount(user);
    }
#endif
    #endregion
}
