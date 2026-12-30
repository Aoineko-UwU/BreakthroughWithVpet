using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 玩法对象回收协议
/// - 租出时重置本次游戏状态，归还前解除外部引用和运行中的表现
/// </summary>
public interface IPoolLifecycle
{
    /// <summary>在对象激活并完成定位后初始化本次租用</summary>
    void OnRent();

    /// <summary>归还到闲置队列前清理本次租用</summary>
    void OnReturn();
}

/// <summary>
/// 通用对象池管理类
/// - 按预制体复用短生命周期对象，减少重复实例化和销毁带来的开销。
/// </summary>
public sealed class ObjectPoolManager : Singleton<ObjectPoolManager>
{
    #region 池数据

    /// <summary>按预制体保存的闲置实例队列。</summary>
    private readonly Dictionary<GameObject, Queue<GameObject>> pools = new();

    /// <summary>按实例反查所属预制体，供对象主动归还对象池。</summary>
    private readonly Dictionary<GameObject, GameObject> instanceSources = new();

    /// <summary>当前已借出的实例，避免同一对象重复归还和重复入队。</summary>
    private readonly HashSet<GameObject> rentedInstances = new();

    /// <summary>实例最近一次借出的编号，用于识别过期的延迟归还请求。</summary>
    private readonly Dictionary<GameObject, ulong> rentalIds = new();

    /// <summary>下一个借出编号；每次取出实例时递增。</summary>
    private ulong nextRentalId;

    /// <summary>闲置对象统一挂载的隐藏父节点。</summary>
    private Transform poolRoot;

    #endregion

    #region 生命周期与实例获取

    /// <summary>对象池管理器跨场景保留，供各表现系统共享。</summary>
    protected override bool PersistAcrossScenes => true;

    /// <summary>初始化闲置对象父节点。</summary>
    protected override void Awake()
    {
        base.Awake();
        if (Instance != this)
            return;

        GameObject root = new GameObject("PooledObjects");
        root.transform.SetParent(transform);
        poolRoot = root.transform;
        SceneManager.sceneUnloaded += ForgetDestroyed;
    }

    /// <summary>解除场景回调并清空单例</summary>
    protected override void OnDestroy()
    {
        SceneManager.sceneUnloaded -= ForgetDestroyed;
        base.OnDestroy();
    }

    /// <summary>清除随关卡销毁的活动实例，避免常驻池保留无效键</summary>
    /// <param name="scene">刚卸载的关卡场景</param>
    private void ForgetDestroyed(Scene scene)
    {
        foreach (var obj in new List<GameObject>(instanceSources.Keys))
        {
            if (obj) continue;
            rentedInstances.Remove(obj);
            rentalIds.Remove(obj);
            instanceSources.Remove(obj);
        }
    }

    /// <summary>
    /// 获取现有对象池；不存在时创建一个跨场景对象池管理器。
    /// </summary>
    /// <returns>可用的对象池管理器实例。</returns>
    public static ObjectPoolManager GetOrCreate()
    {
        if (Instance != null)
            return Instance;

        ObjectPoolManager existing = FindObjectOfType<ObjectPoolManager>();
        if (existing != null)
            return existing;

        return new GameObject(nameof(ObjectPoolManager)).AddComponent<ObjectPoolManager>();
    }

    #endregion

    #region 对象获取与归还

    /// <summary>
    /// 从指定预制体的对象池获取实例；首次使用时按需创建对象。
    /// </summary>
    /// <param name="prefab">需要复用的预制体。</param>
    /// <param name="position">实例的世界坐标。</param>
    /// <param name="rotation">实例的世界旋转。</param>
    /// <param name="parent">实例启用后的父节点。</param>
    /// <returns>已经启用的对象实例；预制体为空时返回null。</returns>
    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
    {
        if (prefab == null)
            return null;

        if (!pools.TryGetValue(prefab, out Queue<GameObject> pool))
        {
            pool = new Queue<GameObject>();
            pools[prefab] = pool;
        }

        GameObject instance = null;
        while (pool.Count > 0 && instance == null)
        {
            GameObject candidate = pool.Dequeue();
            if (candidate == null)
            {
                if (!ReferenceEquals(candidate, null))
                {
                    instanceSources.Remove(candidate);
                    rentalIds.Remove(candidate);
                }
                continue;
            }

            // 已借出的对象不应再次交付，即使队列中残留了旧条目。
            if (!rentedInstances.Contains(candidate))
                instance = candidate;
        }

        if (instance == null)
        {
            instance = Instantiate(prefab, position, rotation, parent);
            instanceSources[instance] = prefab;
        }
        else
        {
            Transform instanceTransform = instance.transform;
            instanceTransform.SetParent(parent, false);
            // 从常驻池取出的无父节点对象必须归当前场景所有。
            if (!parent && instance.scene != SceneManager.GetActiveScene())
                SceneManager.MoveGameObjectToScene(instance, SceneManager.GetActiveScene());
            instanceTransform.localScale = prefab.transform.localScale;
            instanceTransform.SetPositionAndRotation(position, rotation);
        }
        rentedInstances.Add(instance);
        rentalIds[instance] = ++nextRentalId;
        instance.SetActive(true);
        if (instance.TryGetComponent<IPoolLifecycle>(out var active)) active.OnRent();
        return instance;
    }

    /// <summary>
    /// 将实例归还到所属对象池；不是由对象池创建的对象不会被处理。
    /// </summary>
    /// <param name="instance">需要归还的对象实例。</param>
    /// <returns>实例属于当前对象池并成功归还时为true。</returns>
    public bool Release(GameObject instance)
    {
        if (instance == null || !instanceSources.TryGetValue(instance, out GameObject prefab)
            || !rentedInstances.Remove(instance))
            return false;

        if (!pools.TryGetValue(prefab, out Queue<GameObject> pool))
        {
            pool = new Queue<GameObject>();
            pools[prefab] = pool;
        }

        if (instance.TryGetComponent<IPoolLifecycle>(out var active)) active.OnReturn();
        instance.SetActive(false);
        instance.transform.SetParent(poolRoot);
        pool.Enqueue(instance);
        return true;
    }

    /// <summary>
    /// 延迟将实例归还对象池；实例已提前归还时不会重复入队。
    /// </summary>
    /// <param name="instance">需要延迟归还的对象实例。</param>
    /// <param name="delay">延迟时间，单位为秒。</param>
    public void ReleaseAfter(GameObject instance, float delay)
    {
        if (instance != null && rentedInstances.Contains(instance)
            && rentalIds.TryGetValue(instance, out ulong rentalId))
            StartCoroutine(ReleaseAfterRoutine(instance, delay, rentalId));
    }

    /// <summary>等待指定时长后执行对象归还。</summary>
    /// <param name="instance">需要归还的对象实例。</param>
    /// <param name="delay">等待时长，单位为秒。</param>
    /// <param name="rentalId">发起延迟归还时的借出编号。</param>
    /// <returns>控制延迟归还的协程迭代器。</returns>
    private IEnumerator ReleaseAfterRoutine(GameObject instance, float delay, ulong rentalId)
    {
        yield return new WaitForSeconds(delay);
        if (instance != null && rentalIds.TryGetValue(instance, out ulong currentRentalId)
            && currentRentalId == rentalId)
            Release(instance);
    }

    /// <summary>
    /// 尝试通过全局对象池归还实例，供对象自身的生命周期脚本调用。
    /// </summary>
    /// <param name="instance">需要归还的对象实例。</param>
    /// <returns>对象池存在且成功归还时为true。</returns>
    public static bool TryRelease(GameObject instance)
    {
        return Instance != null && Instance.Release(instance);
    }

    #endregion
}
