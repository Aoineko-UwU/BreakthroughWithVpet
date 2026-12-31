using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// Addressables资源管理类
/// - 统一负责资源加载、按地址缓存以及句柄释放。
/// </summary>
public sealed class AddressableManager : Singleton<AddressableManager>
{
    #region 缓存与所有权

    /// <summary>
    /// 异步资源条目
    /// - 完成前合并回调，切换完成后再释放不属于新范围的句柄
    /// </summary>
    private sealed class Entry
    {
        /// <summary>资源管理器持有的操作句柄</summary>
        public AsyncOperationHandle Handle;
        /// <summary>成功后可同步获取的对象</summary>
        public UnityEngine.Object Asset;
        /// <summary>共享同一次加载的订阅者</summary>
        public readonly List<Action<UnityEngine.Object>> Waiting = new();
        /// <summary>跨场景保留的按钮音效</summary>
        public bool Resident;
        /// <summary>允许复用的正式或教学主题</summary>
        public string Theme;
        /// <summary>最近请求这个地址的场景清单</summary>
        public SceneContent Level;
    }

    /// <summary>地址到唯一加载操作的映射</summary>
    private readonly Dictionary<string, Entry> entries = new();
    /// <summary>已经交给当前场景的清单</summary>
    public SceneContent Active { get; private set; }
    /// <summary>预热完成后才允许切场</summary>
    public SceneContent Prepared { get; private set; }
    /// <summary>最近一次预热失败的地址</summary>
    public string FailedKey { get; private set; }

    #endregion

    #region 生命周期与实例获取

    /// <summary>该管理器跨场景保留，供所有需要Addressables资源的管理器共享。</summary>
    protected override bool PersistAcrossScenes => true;

    /// <summary>
    /// 获取现有管理器；不存在时在指定宿主下创建跨场景管理器。
    /// </summary>
    /// <param name="host">创建管理器时使用的宿主对象；为空时创建独立对象。</param>
    /// <returns>可用的Addressables管理器实例。</returns>
    public static AddressableManager GetOrCreate(GameObject host = null)
    {
        if (Instance != null)
            return Instance;

        AddressableManager existing = FindObjectOfType<AddressableManager>();
        if (existing != null)
            return existing;

        GameObject managerObject = host != null ? host : new GameObject(nameof(AddressableManager));
        return managerObject.AddComponent<AddressableManager>();
    }

    /// <summary>
    /// 释放所有仍有效的资源句柄，再清理单例引用。
    /// </summary>
    protected override void OnDestroy()
    {
        foreach (var entry in entries.Values)
            if (entry.Handle.IsValid()) Addressables.Release(entry.Handle);
        entries.Clear();
        base.OnDestroy();
    }

    #endregion

    #region 地址加载与缓存

    /// <summary>尝试读取已加载的资源</summary>
    /// <typeparam name="T">请求类型</typeparam>
    /// <param name="key">资源地址</param>
    /// <param name="result">缓存中的资源</param>
    /// <returns>是否命中并且类型正确</returns>
    public bool TryGetCached<T>(string key, out T result) where T : UnityEngine.Object
    {
        result = !string.IsNullOrEmpty(key) && entries.TryGetValue(key, out var entry) ? entry.Asset as T : null;
        return result != null;
    }

    /// <summary>按需取用当前局资源，按钮音效跨场景保留</summary>
    /// <typeparam name="T">资源类型</typeparam>
    /// <param name="key">资源地址</param>
    /// <param name="onLoaded">仅在成功时调用</param>
    public void LoadAsset<T>(string key, Action<T> onLoaded) where T : UnityEngine.Object
    {
        if (string.IsNullOrWhiteSpace(key) || onLoaded == null) return;
        Request<T>(key, Active, false, value => { if (value) onLoaded(value); });
    }

    /// <summary>按地址合并同一时刻的请求，明确具体类型以支持单精灵纹理</summary>
    /// <typeparam name="T">资源类型</typeparam>
    /// <param name="key">资源地址</param>
    /// <param name="owner">当前或下一场景</param>
    /// <param name="shared">是否由主题持有</param>
    /// <param name="callback">失败时收到空引用</param>
    private void Request<T>(string key, SceneContent owner, bool shared, Action<T> callback) where T : UnityEngine.Object
    {
        bool fresh = !entries.TryGetValue(key, out var entry);
        if (fresh) entries.Add(key, entry = new Entry());
        if (key.StartsWith("button_", StringComparison.Ordinal)) entry.Resident = true;
        else if (shared) entry.Theme = owner.Theme;
        // 淡出时旧场景的最后一个音效不能抢回已由下一场景预热的地址。
        else if (owner != Active || entry.Level == null || entry.Level == Active) entry.Level = owner;
        if (entry.Asset)
        {
            callback(entry.Asset as T);
            return;
        }
        entry.Waiting.Add(asset => callback(asset as T));
        if (!fresh) return;
        try
        {
            var handle = Addressables.LoadAssetAsync<T>(key);
            entry.Handle = handle;
            handle.Completed += op => Complete(key, entry, op.Status == AsyncOperationStatus.Succeeded ? op.Result : null);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"无法发起加载 [{key}] {ex.Message}");
            Complete(key, entry, null);
        }
    }

    /// <summary>先清除失败条目再通知订阅者，允许回调立即重试</summary>
    /// <param name="key">资源地址</param>
    /// <param name="entry">首次请求登记的条目</param>
    /// <param name="asset">资源或失败的空值</param>
    private void Complete(string key, Entry entry, UnityEngine.Object asset)
    {
        // 已回收的异步操作即使晚到，也不得覆盖同键的新一代请求。
        if (!entries.TryGetValue(key, out var current) || current != entry) return;
        entry.Asset = asset;
        if (!asset) Release(key);
        foreach (var callback in entry.Waiting)
        {
            try { callback(asset); }
            catch (Exception ex) { Debug.LogException(ex); }
        }
        entry.Waiting.Clear();
    }

    /// <summary>仅释放本管理器持有的一次引用</summary>
    /// <param name="key">待回收的资源地址</param>
    private void Release(string key)
    {
        var handle = entries[key].Handle;
        entries.Remove(key);
        if (handle.IsValid()) Addressables.Release(handle);
    }

    #endregion

    #region 场景预热与交接

    /// <summary>并发加载必要的远景、单关布景和常用音频，单次失败自动再试一次</summary>
    /// <param name="plan">即将激活的清单</param>
    /// <returns>全部加载完成或两次尝试失败后结束的迭代器</returns>
    public IEnumerator PrepareScene(SceneContent plan)
    {
        Prepared = null;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            int pending = 0;
            FailedKey = null;
            void Require<T>(string key, bool shared = false) where T : UnityEngine.Object
            {
                if (string.IsNullOrEmpty(key)) return;
                pending++;
                Request<T>(key, plan, shared, asset =>
                {
                    if (!asset) FailedKey = key;
                    pending--;
                });
            }
            Require<AudioClip>("button_click");
            Require<AudioClip>(plan.Music);
            if (plan.IsMenu)
            {
                foreach (string track in SceneContent.MenuPlaylist) Require<AudioClip>(track);
            }
            else
            {
                Require<AudioClip>("cat01");
                Require<AudioClip>("cat02");
            }
            Require<Sprite>(plan.Background, !plan.IsMenu);
            Require<Sprite>(plan.Lake, !plan.IsMenu);
            Require<Sprite>(plan.DayLake, !plan.IsMenu);
            Require<Sprite>(plan.DayBackground, !plan.IsMenu);
            Require<Sprite>(plan.DayTrees);
            Require<Sprite>(plan.Trees);
            Require<GameObject>(plan.Prefab);
            while (pending > 0) yield return null;
            if (FailedKey == null)
            {
                Prepared = plan;
                yield break;
            }
            if (attempt == 0) yield return new WaitForSecondsRealtime(.3f);
        }
    }

    /// <summary>在允许激活前交接资源，供新场景的 Awake 和 Start 同步读取</summary>
    /// <param name="plan">已经预热完成的场景</param>
    public void Activate(SceneContent plan)
    {
        if (plan == null || Prepared != plan) throw new InvalidOperationException("资源清单尚未准备好");
        Active = plan;
        Prepared = null;
    }

    /// <summary>旧场景完全卸载后回收旧关卡，保留常驻资源和同主题的关卡共享资源</summary>
    public void ReleaseUnused()
    {
        if (Active == null) return;
        foreach (var key in new List<string>(entries.Keys))
        {
            var entry = entries[key];
            if (entry.Resident || entry.Level == Active || (!Active.IsMenu && entry.Theme == Active.Theme)) continue;
            Release(key);
        }
    }

    /// <summary>兼容在编辑器直接打开场景以及首次冷启动</summary>
    /// <param name="scene">已打开的场景名称</param>
    /// <returns>在直接启动时预取可用的背景，切场进入时立即结束</returns>
    public IEnumerator EnsureScene(string scene)
    {
        if (Active?.Scene == scene) yield break;
        var plan = SceneContent.ForScene(scene);
        yield return PrepareScene(plan);
        if (Prepared == plan)
        {
            Activate(plan);
            ReleaseUnused();
        }
        else Debug.LogWarning("直接进入场景时未能载入 " + FailedKey);
    }

    #endregion
}
