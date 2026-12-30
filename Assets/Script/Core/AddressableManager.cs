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
    #region 预加载配置与缓存

    /// <summary>按资源主键缓存已经加载完成的资源结果。</summary>
    private readonly Dictionary<string, UnityEngine.Object> cachedResults = new();

    /// <summary>按资源主键缓存对应的资源句柄，管理器销毁时统一释放。</summary>
    private readonly Dictionary<string, AsyncOperationHandle> cachedHandles = new();

    /// <summary>按资源主键合并并发加载请求，避免同一资源重复发起加载。</summary>
    private readonly Dictionary<string, List<Action<UnityEngine.Object>>> pendingLoads = new();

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
        foreach (AsyncOperationHandle handle in cachedHandles.Values)
        {
            if (handle.IsValid())
                Addressables.Release(handle);
        }

        cachedHandles.Clear();
        cachedResults.Clear();
        pendingLoads.Clear();
        base.OnDestroy();
    }

    #endregion

    #region 地址加载与缓存

    /// <summary>
    /// 获取已缓存的指定类型资源；缓存不存在或类型不匹配时返回false。
    /// </summary>
    /// <typeparam name="T">资源类型。</typeparam>
    /// <param name="key">资源地址或主键。</param>
    /// <param name="result">缓存中的资源结果。</param>
    /// <returns>找到指定类型的缓存资源时为true。</returns>
    public bool TryGetCached<T>(string key, out T result) where T : UnityEngine.Object
    {
        result = null;
        if (string.IsNullOrWhiteSpace(key) || !cachedResults.TryGetValue(key, out UnityEngine.Object cachedResult))
            return false;

        result = cachedResult as T;
        return result != null;
    }

    /// <summary>
    /// 优先从缓存返回资源；缓存未命中时异步加载，并合并相同资源的并发请求。
    /// </summary>
    /// <typeparam name="T">资源类型。</typeparam>
    /// <param name="key">资源地址、GUID或其他Addressables主键。</param>
    /// <param name="onLoaded">加载成功后的回调；失败或参数无效时不调用。</param>
    public void LoadAsset<T>(string key, Action<T> onLoaded) where T : UnityEngine.Object
    {
        if (string.IsNullOrWhiteSpace(key) || onLoaded == null)
            return;

        if (TryGetCached(key, out T cachedResult))
        {
            onLoaded(cachedResult);
            return;
        }

        if (pendingLoads.TryGetValue(key, out List<Action<UnityEngine.Object>> callbacks))
        {
            callbacks.Add(result => InvokeTypedCallback(result, onLoaded, key));
            return;
        }

        pendingLoads[key] = new List<Action<UnityEngine.Object>>
        {
            result => InvokeTypedCallback(result, onLoaded, key)
        };

        AsyncOperationHandle<UnityEngine.Object> handle = Addressables.LoadAssetAsync<UnityEngine.Object>(key);
        handle.Completed += completedHandle =>
        {
            if (!pendingLoads.TryGetValue(key, out List<Action<UnityEngine.Object>> pendingCallbacks))
                return;

            pendingLoads.Remove(key);

            if (completedHandle.Status != AsyncOperationStatus.Succeeded || completedHandle.Result == null)
            {
                Debug.LogError($"Addressables资源加载失败 [{key}]: {completedHandle.OperationException}");
                if (completedHandle.IsValid())
                    Addressables.Release(completedHandle);
                return;
            }

            CacheAsset(key, completedHandle.Result, completedHandle);
            foreach (Action<UnityEngine.Object> callback in pendingCallbacks)
                callback(completedHandle.Result);
        };
    }

    /// <summary>
    /// 缓存资源结果和句柄；并发加载同一资源时只保留先完成的句柄并释放重复句柄。
    /// </summary>
    /// <param name="key">资源主键。</param>
    /// <param name="result">资源加载结果。</param>
    /// <param name="handle">资源加载句柄。</param>
    private void CacheAsset(string key, UnityEngine.Object result, AsyncOperationHandle handle)
    {
        if (cachedHandles.TryGetValue(key, out AsyncOperationHandle existingHandle) && existingHandle.IsValid())
        {
            if (handle.IsValid())
                Addressables.Release(handle);
            return;
        }

        cachedResults[key] = result;
        cachedHandles[key] = handle;
    }

    /// <summary>将资源结果转换为调用方要求的类型，并在类型不匹配时输出诊断。</summary>
    /// <typeparam name="T">调用方要求的资源类型。</typeparam>
    /// <param name="result">Addressables返回的资源结果。</param>
    /// <param name="callback">类型转换成功后的调用方回调。</param>
    /// <param name="key">用于日志定位的资源主键。</param>
    private static void InvokeTypedCallback<T>(UnityEngine.Object result, Action<T> callback, string key) where T : UnityEngine.Object
    {
        if (result is T typedResult)
        {
            callback(typedResult);
            return;
        }

        Debug.LogError($"Addressables资源类型不匹配 [{key}]，期望 {typeof(T).Name}，实际 {result?.GetType().Name}");
    }

    #endregion

    // The source pools are stopped before releasing their clips. Keep common UI sounds warm.
    /// <summary>回收目标场景不再使用的音频并预热常用片段</summary>
    /// <param name="menu">是否切换到菜单场景</param>
    /// <returns>控制资源释放及预热顺序的迭代器</returns>
    public IEnumerator PrepareScene(bool menu)
    {
        string[] keys = menu ? new[] { "MenuMusic", "button_click" } : new[] { "GameMusic", "cat01", "cat02" };
        foreach (var key in new List<string>(cachedHandles.Keys))
        {
            if (key.StartsWith("button_", StringComparison.Ordinal) || Array.IndexOf(keys, key) >= 0 ||
                !(cachedResults[key] is AudioClip)) continue;
            var handle = cachedHandles[key];
            cachedHandles.Remove(key);
            cachedResults.Remove(key);
            if (handle.IsValid()) Addressables.Release(handle);
        }
        foreach (var key in keys) LoadAsset<AudioClip>(key, _ => { });
        foreach (var key in keys)
            while (pendingLoads.ContainsKey(key)) yield return null;
    }
}
