using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

/// <summary>
/// 独立存档位
/// - 只向当前账号的一个位置提交完整副本，保留建档身份和前一版本，便于以后识别云端分歧
/// </summary>
public sealed class ProgressFile
{
    #region 存档身份和快照

    /// <summary>
    /// 存档信封
    /// - 删除也保留修订记录，旧副本不能充当新档的备份
    /// </summary>
    [Serializable]
    private sealed class Record
    {
        /// <summary>格式、位置、修订和保存时刻</summary>
        public int version, slot;
        public long revision, utcTicks;
        /// <summary>账号、建档编号、上次提交标识、正文和本次完整性摘要</summary>
        public string account, identity, parent, payload, checksum;
        /// <summary>已清空位置的删除记录</summary>
        public bool deleted;
    }

    private const int Version = 3;
    /// <summary>每个账号固定拥有的独立存档位置数量</summary>
    public const int SlotCount = 3;
    private readonly string root, path;
    private Record head;
    private string source;
    private PlayerProgress data = new();
    /// <summary>稳定的本机或平台账号</summary>
    public string Account { get; }
    /// <summary>从 1 开始的存档位</summary>
    public int Slot { get; }
    /// <summary>每次建档生成独立编号</summary>
    public string Identity => head?.identity ?? "";
    /// <summary>用于判定异步写入是否已经过期</summary>
    public string RevisionId => head?.checksum ?? "";
    /// <summary>损坏、版本超前或冲突时不自动覆盖</summary>
    public bool ReadOnly { get; private set; }
    /// <summary>已提交且可用的存档</summary>
    public bool Created => !ReadOnly && head != null && !head.deleted;
    /// <summary>界面和平台获得只读快照，不直接持有可变集合</summary>
    public PlayerProgress Data => data.Copy();
    /// <summary>当前难度，空位仅用于建档预览</summary>
    public GameDifficultyLevel Difficulty => data.Difficulty;
    /// <summary>最近的正式地图编号</summary>
    public string Level => Created ? data.level : "";

    /// <summary>只允许本机或规范的十进制平台账号</summary>
    /// <param name="user">平台编号或 local</param>
    internal static void ValidateAccount(string user)
    {
        if (user != "local" && (!ulong.TryParse(user, out var id) || id == 0 || id.ToString() != user))
            throw new ArgumentException("无效的账号", nameof(user));
    }

    /// <summary>只读取指定位置。空位不会创建文件或锁定难度</summary>
    /// <param name="root">进度目录</param>
    /// <param name="user">账号标识</param>
    /// <param name="slot">位置 1 至 3</param>
    public ProgressFile(string root, string user, int slot)
    {
        ValidateAccount(user);
        if (slot < 1 || slot > SlotCount) throw new ArgumentOutOfRangeException(nameof(slot));
        this.root = root;
        Account = user;
        Slot = slot;
        path = Path.Combine(root, user, "slots", slot + ".json");
        try
        {
            Read(path);
            Read(path + ".tmp");
            Read(path + ".bak");
            if (head == null && (File.Exists(path) || File.Exists(path + ".bak") || File.Exists(path + ".tmp")))
                ReadOnly = true;
        }
        catch (Exception error) when (IsStorageError(error)) { ReadOnly = true; }
    }

    #endregion

    #region 校验和中断恢复

    /// <summary>只处理存储异常，逻辑错误仍交给调用方</summary>
    /// <param name="error">文件系统异常</param>
    /// <returns>是否无法访问文件</returns>
    private static bool IsStorageError(Exception error) => error is IOException || error is UnauthorizedAccessException;

    /// <summary>识别内容意外损坏，包含账号、位置和写入链</summary>
    /// <param name="r">待核对的信封</param>
    /// <returns>本次修订的标识</returns>
    private static string Digest(Record r)
    {
        using var sha = SHA256.Create();
        string value = FormattableString.Invariant($"{r.version}|{r.account}|{r.slot}|{r.identity}|{r.revision}|{r.parent}|{r.utcTicks}|{r.deleted}|{r.payload}");
        return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(value)));
    }

    /// <summary>恢复完整的最新副本。不同账号、位置、同代分歧或未来版本禁止覆盖</summary>
    /// <param name="candidate">主档、待提交文件或备份</param>
    private void Read(string candidate)
    {
        if (!File.Exists(candidate)) return;
        try
        {
            string json = File.ReadAllText(candidate, Encoding.UTF8).TrimEnd();
            if (!json.EndsWith("}", StringComparison.Ordinal)) return;
            var r = JsonUtility.FromJson<Record>(json);
            if (r == null) return;
            if (r.version > Version || (r.version == Version && (r.account != Account || r.slot != Slot)))
            {
                ReadOnly = true;
                return;
            }
            if (r.version != Version || r.revision < 1 || !Guid.TryParseExact(r.identity, "N", out _) ||
                r.checksum != Digest(r) || string.IsNullOrEmpty(r.payload)) return;
            var body = JsonUtility.FromJson<PlayerProgress>(r.payload);
            if (body == null || !r.deleted && !body.Valid()) return;
            if (head != null)
            {
                if (r.revision == head.revision && r.checksum != head.checksum) ReadOnly = true;
                if (r.revision <= head.revision) return;
                if (r.parent != head.checksum || r.identity != head.identity && !head.deleted)
                {
                    ReadOnly = true;
                    return;
                }
            }
            source = candidate;
            head = r;
            data = r.deleted ? new PlayerProgress() : body;
        }
        catch (ArgumentException) { /* 跳过截断的 JSON，再检查其余副本 */ }
    }

    /// <summary>提交前重新核对当前修订，过期实例不能覆盖同一位置的新档</summary>
    /// <param name="body">已准备好的数据副本</param>
    /// <param name="deleted">是否写入删除记录</param>
    /// <returns>新修订已持久化</returns>
    private bool Commit(PlayerProgress body, bool deleted = false)
    {
        if (ReadOnly || !deleted && !body.Valid()) return false;
        var latest = new ProgressFile(root, Account, Slot);
        if (latest.ReadOnly || latest.RevisionId != RevisionId) return false;
        var next = new Record
        {
            version = Version, account = Account, slot = Slot, deleted = deleted,
            identity = Created ? Identity : Guid.NewGuid().ToString("N"),
            revision = (head?.revision ?? 0) + 1, parent = RevisionId,
            utcTicks = DateTime.UtcNow.Ticks, payload = JsonUtility.ToJson(body)
        };
        next.checksum = Digest(next);
        string pending = path + ".tmp", stage = path + ".writing", backup = path + ".bak";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            // 断电后可能只有临时文件可用。先提交它，再复用同一个临时文件名。
            source = latest.source;
            if (source == pending)
            {
                File.Delete(path);
                File.Move(pending, path);
                source = path;
            }
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(next));
            using (var stream = new FileStream(stage, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            File.Delete(pending);
            // 只有完整刷盘、原子改名后的文件才允许恢复，失败的写入不成为新档。
            File.Move(stage, pending);
        }
        catch (Exception error) when (IsStorageError(error)) { return false; }

        head = next;
        data = body;
        try
        {
            if (deleted || source == path) File.Delete(backup);
            if (!deleted && source == path) File.Move(path, backup);
            else File.Delete(path);
            File.Move(pending, path);
            source = path;
        }
        catch (Exception error) when (IsStorageError(error))
        {
            // 完整修订已经落盘，下一次读取从临时文件接续。
            source = pending;
            Debug.LogWarning("存档已写入临时副本，等待恢复 " + error.Message);
        }
        return true;
    }

    #endregion

    #region 游戏进度写入

    /// <summary>仅空位允许一次性选定难度</summary>
    /// <param name="value">建档难度</param>
    /// <returns>是否成功建档</returns>
    public bool Create(GameDifficultyLevel value) => !Created &&
        Commit(new PlayerProgress { difficulty = PlayerProgress.DifficultyId(value) });

    /// <summary>对独立快照做一次事务更新。拒绝换难度或移除永久饰品</summary>
    /// <param name="revision">操作开始时的修订标识</param>
    /// <param name="candidate">同时包含金额、奖励与装备的完整变更</param>
    /// <returns>校验和写入均成功</returns>
    public bool TrySave(string revision, PlayerProgress candidate)
    {
        if (!Created || candidate == null || revision != RevisionId || candidate.difficulty != data.difficulty ||
            !candidate.Valid() || !data.owned.TrueForAll(candidate.owned.Contains) ||
            !data.claimed.TrueForAll(candidate.claimed.Contains) || !data.played.TrueForAll(candidate.played.Contains) ||
            !data.cleared.TrueForAll(candidate.cleared.Contains) || candidate.equipped.Count < data.equipped.Count ||
            data.answered && !candidate.answered || data.entered && !candidate.entered ||
            data.completed && !candidate.completed) return false;
        return Commit(candidate.Copy());
    }

    /// <summary>保存是否答复、进入或完成教学，重复触发无需写盘</summary>
    /// <param name="entered">教学场景已进入</param>
    /// <param name="completed">抵达终点</param>
    /// <returns>记录已保存</returns>
    public bool MarkTutorial(bool entered, bool completed)
    {
        if (!Created) return false;
        if (data.answered && (!entered || data.entered) && (!completed || data.completed)) return true;
        var body = Data;
        body.answered = true;
        body.entered |= entered || completed;
        body.completed |= completed;
        return Commit(body);
    }

    /// <summary>普通饰品只入库一次，小背包由森林首关单独发放</summary>
    /// <param name="id">目录内的稳定编号</param>
    /// <returns>本次确实新增了一件收藏</returns>
    public bool UnlockAccessory(string id)
    {
        if (!Created || id == PlayerProgress.Bag || data.owned.Contains(id) ||
            AccessoryCatalog.Current.Find(id) == null) return false;
        var body = Data;
        body.owned.Add(id);
        return Commit(body);
    }

    /// <summary>营地装备、替换或卸下。目标格与仓库共用一次写盘，拒绝过期操作</summary>
    /// <param name="revision">玩家看到的存档修订</param>
    /// <param name="slot">从零开始的装备格</param>
    /// <param name="id">目标饰品编号，空字符串表示卸下</param>
    /// <returns>变更已保存</returns>
    public bool ChangeAccessory(string revision, int slot, string id)
    {
        if (!Created || revision != RevisionId || slot < 0 || slot >= data.equipped.Count ||
            data.equipped[slot] == id || id == null) return false;
        if (id != "" && (!data.owned.Contains(id) || data.equipped.Contains(id) ||
            AccessoryCatalog.Current.Find(id) == null)) return false;
        var body = Data;
        body.equipped[slot] = id;
        return TrySave(revision, body);
    }

    /// <summary>森林首关的永久领取与首次自动装备一起提交</summary>
    /// <param name="level">本次进入的关卡</param>
    /// <returns>此档已拥有小背包</returns>
    public bool CollectBag(string level)
    {
        if (!Created || level != SceneContent.FirstForest) return false;
        if (data.owned.Contains(PlayerProgress.Bag)) return true;
        var body = Data;
        body.owned.Add(PlayerProgress.Bag);
        int empty = body.equipped.IndexOf("");
        body.equipped[Math.Max(0, empty)] = PlayerProgress.Bag;
        return Commit(body);
    }

    /// <summary>玩家确认删除后保留空位修订，阻止旧文件重新生效</summary>
    /// <returns>删除记录已写入</returns>
    public bool Delete() => Created && Commit(new PlayerProgress(), true);

#if UNITY_EDITOR
    /// <summary>编辑器专用，移除当前位置的全部磁盘副本</summary>
    public void Clear()
    {
        if (Directory.Exists(Path.GetDirectoryName(path)))
            foreach (var suffix in new[] { ".writing", ".tmp", ".bak", "" }) File.Delete(path + suffix);
        data = new PlayerProgress();
        head = null;
        source = null;
        ReadOnly = false;
    }
#endif
    #endregion
}
