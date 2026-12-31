using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using UnityEngine;

/// <summary>
/// 玩家永久进度
/// - 仅保存双端共用的里程碑和永久能力，不保存画质、重生点、背包内容或教学道具
/// </summary>
[Serializable]
public sealed class PlayerProgress
{
    #region 存档字段

    /// <summary>是否已经开始教学</summary>
    public bool entered;
    /// <summary>是否已经完成教学</summary>
    public bool completed;
    /// <summary>是否在森林首关拾取了小背包</summary>
    public bool smallBag;
    /// <summary>最近抵达的正式关卡，空值表示尚未开始</summary>
    public string level = "";

    #endregion
}

/// <summary>
/// 账号进度文件
/// - 同目录先写临时文件，再轮转上一版。读取时按修订号选择通过校验的完整副本
/// </summary>
public sealed class ProgressFile
{
    #region 存档格式和账号

    /// <summary>
    /// 存档信封
    /// - 第一版只有教学标志，第二版加入稳定账号、独立进度数据和内容校验
    /// </summary>
    [Serializable]
    private sealed class Record
    {
        /// <summary>进度格式版本</summary>
        public int version;
        /// <summary>账号内单调增长的写入编号</summary>
        public long revision;
        /// <summary>本机或平台用户标识</summary>
        public string account;
        /// <summary>存档正文</summary>
        public string payload;
        /// <summary>完整性摘要</summary>
        public string checksum;
        /// <summary>兼容第一版的教学字段</summary>
        public bool entered = false, completed = false;
    }

    /// <summary>当前支持的文件格式</summary>
    private const int Version = 2;
    /// <summary>固定账号标识</summary>
    private readonly string account;
    /// <summary>主文件的完整路径</summary>
    private readonly string path;
    /// <summary>最近提交的修订号</summary>
    private long revision;
    /// <summary>最近一次有效的文件位置</summary>
    private string source;
    /// <summary>保护不兼容或损坏的文件</summary>
    private bool readOnly;
    /// <summary>备用档或旧格式需要修复回写</summary>
    private bool dirty;
    /// <summary>当前账号已加载的进度</summary>
    public PlayerProgress Data { get; private set; } = new();
    /// <summary>更新版本或不可恢复的损坏会阻止自动覆盖</summary>
    public bool ReadOnly => readOnly;
    /// <summary>本机或已登录平台账号的文件名</summary>
    public string Account => account;

    /// <summary>从隔离目录打开一个账号，拒绝路径片段和非规范账号</summary>
    /// <param name="root">存档根目录</param>
    /// <param name="user">本机使用 local，平台用户使用十进制账号</param>
    public ProgressFile(string root, string user)
    {
        if (user != "local" && (!ulong.TryParse(user, out var id) || id == 0 || id.ToString() != user))
            throw new ArgumentException("无效的账号", nameof(user));
        account = user;
        path = Path.Combine(root, user, "progress.json");
        try
        {
            foreach (string candidate in new[] { path, path + ".tmp", path + ".bak" })
                if (File.Exists(candidate)) ReadCandidate(candidate);
            if (source == null && (File.Exists(path) || File.Exists(path + ".bak"))) readOnly = true;
            if (!readOnly && dirty) Save();
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            readOnly = true;
            Debug.LogWarning("进度文件无法读取，已停止写入 " + ex.Message);
        }
    }

    /// <summary>校验账号、修订号和原始序列化数据，防止截断或意外串档</summary>
    /// <param name="record">待检查或即将保存的数据</param>
    /// <returns>文件完整性摘要</returns>
    private static string Checksum(Record record)
    {
        using var sha = SHA256.Create();
        string value = FormattableString.Invariant($"{record.version}|{record.account}|{record.revision}|{record.payload}");
        return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(value)));
    }

    /// <summary>选择最新完整记录，发现更高版本时禁止写回</summary>
    /// <param name="candidate">主文件、写入中的副本或上一次成功保存的备份</param>
    private void ReadCandidate(string candidate)
    {
        string json = File.ReadAllText(candidate);
        Record record = null;
        try
        {
            if (json.TrimEnd().EndsWith("}", StringComparison.Ordinal))
                record = JsonUtility.FromJson<Record>(json);
        }
        catch (ArgumentException) { /* 不完整的 JSON 交给其他副本恢复 */ }
        if (record != null && record.version > Version)
        {
            readOnly = true;
            return;
        }
        PlayerProgress loaded = null;
        bool legacy = record?.version == 1 && account == "local" && string.IsNullOrEmpty(record.account)
            && json.Contains("\"entered\"") && json.Contains("\"completed\"");
        if (legacy)
            loaded = new PlayerProgress { entered = record.entered || record.completed, completed = record.completed };
        else if (record?.version == Version && record.account == account && record.revision > 0 &&
                 !string.IsNullOrEmpty(record.payload) && record.checksum == Checksum(record))
            loaded = JsonUtility.FromJson<PlayerProgress>(record.payload);
        if (loaded == null)
        {
            if (candidate == path) dirty = true;
            return;
        }
        if (source != null && record.revision <= revision) return;
        source = candidate;
        revision = record.revision;
        Data = loaded;
        dirty = legacy || source != path;
    }

    #endregion

    #region 迁移和安全提交

    /// <summary>仅迁移到本机账号，提交成功后才允许移除旧记录</summary>
    /// <param name="entered">旧版是否进过教学</param>
    /// <param name="completed">旧版是否通关</param>
    /// <returns>旧进度已经安全落盘</returns>
    public bool ImportTutorial(bool entered, bool completed)
    {
        if (account != "local" || readOnly) return false;
        Data.entered |= entered || completed;
        Data.completed |= completed;
        return Save();
    }

    /// <summary>持久化当前进度，任何一步失败时保留最后一份可恢复记录</summary>
    /// <returns>主文件是否已成功提交</returns>
    public bool Save()
    {
        if (readOnly) return false;
        string temp = path + ".tmp", backup = path + ".bak";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            // 上一次中断在写完临时文件之后，先完成那一次提交，不能直接截断唯一的新档。
            if (source == temp)
            {
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
                source = path;
            }
            var record = new Record
            {
                version = Version, account = account, revision = revision + 1,
                payload = JsonUtility.ToJson(Data)
            };
            record.checksum = Checksum(record);
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(record));
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            // Android 和 Windows 皆用同目录重命名。只允许完好的主档替换备份。
            if (File.Exists(path))
            {
                if (source == path)
                {
                    if (File.Exists(backup)) File.Delete(backup);
                    File.Move(path, backup);
                }
                else File.Delete(path);
            }
            source = temp;
            File.Move(temp, path);
            source = path;
            revision = record.revision;
            dirty = false;
            return true;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            Debug.LogWarning("进度暂未保存 " + ex.Message);
            return false;
        }
    }

    /// <summary>在森林首关领取永久小背包，写入失败时允许玩家重新拾取</summary>
    /// <param name="level">当前正式关卡编号</param>
    /// <returns>本账号已拥有永久小背包</returns>
    public bool CollectBag(string level)
    {
        if (level != SceneContent.FirstForest) return false;
        if (Data.smallBag) return true;
        Data.smallBag = true;
        if (Save()) return true;
        Data.smallBag = false;
        return false;
    }

    /// <summary>仅清除本账号的进度副本，保留系统设置和其他账号</summary>
    public void Clear()
    {
        foreach (var suffix in new[] { ".tmp", ".bak", "" })
            if (File.Exists(path + suffix)) File.Delete(path + suffix);
        Data = new PlayerProgress();
        revision = 0;
        source = null;
        readOnly = dirty = false;
    }

    #endregion
}

/// <summary>
/// 当前游戏存档
/// - 在加载菜单前选定账号，旧版教学数据只归本机所有
/// </summary>
public static class GameProgress
{
    #region 选择账号和旧记录迁移

    /// <summary>当前账号的独立存档实例</summary>
    private static ProgressFile current;
    /// <summary>默认使用离线本机进度</summary>
    public static ProgressFile Current => current ??= Open("local");

    /// <summary>将一次性重生信息按账号留在设备，兼容本机旧键</summary>
    /// <param name="key">本机重生记录的键名</param>
    /// <returns>当前账号专用键名</returns>
    public static string DeviceKey(string key) => Current.Account == "local" ? key : Current.Account + "." + key;

    /// <summary>关闭域重载的编辑器也要在新一局重新读取文件</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => current = null;

    /// <summary>在进入主菜单前由平台服务切换账号</summary>
    /// <param name="user">本机 local 或十进制平台账号</param>
    public static void SelectAccount(string user) => current = Open(user);

    /// <summary>解析进度目录并迁移旧版教学记录</summary>
    /// <param name="user">账号标识</param>
    /// <returns>隔离的读写实例</returns>
    private static ProgressFile Open(string user)
    {
        var file = new ProgressFile(Path.Combine(Application.persistentDataPath, "Saves"), user);
        if (file.ReadOnly) Debug.LogWarning("当前进度无法安全写入，原始存档已保留");
        if (user == "local" && (PlayerPrefs.HasKey(TutorialProgress.Visit) || PlayerPrefs.HasKey(TutorialProgress.Finish))
            && file.ImportTutorial(PlayerPrefs.GetInt(TutorialProgress.Visit) == 1, PlayerPrefs.GetInt(TutorialProgress.Finish) == 1))
        {
            PlayerPrefs.DeleteKey(TutorialProgress.Visit);
            PlayerPrefs.DeleteKey(TutorialProgress.Finish);
            PlayerPrefs.Save();
        }
        return file;
    }

    #endregion
}
