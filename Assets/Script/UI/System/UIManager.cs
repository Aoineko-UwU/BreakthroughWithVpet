using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// 全局UI管理器
/// - 统一注册、打开、关闭和栈管理非HUD界面，避免业务脚本依赖具体场景层级。
/// </summary>
public sealed class UIManager : Singleton<UIManager>
{
    #region Inspector配置

    /// <summary>UI注册表；为空时尝试从Resources/UI/UIRegistry加载。</summary>
    [Tooltip("集中配置所有可打开的非HUD界面。")]
    [SerializeField] private UIRegistry registry;

    #endregion

    #region 运行时状态

    /// <summary>全局UI根节点。</summary>
    private UIRoot uiRoot;

    /// <summary>每个UI层级独立维护一个窗口栈。</summary>
    private readonly Dictionary<UILayer, UIStack> stacks = new();

    /// <summary>按UI Key保存当前已经创建的窗口实例。</summary>
    private readonly Dictionary<string, List<UIWindow>> activeWindows = new(StringComparer.Ordinal);

    /// <summary>按Key缓存可复用的关闭窗口。</summary>
    private readonly Dictionary<string, UIWindow> cachedWindows = new(StringComparer.Ordinal);

    /// <summary>当前显示的页面窗口；主菜单可以作为场景页面注册。</summary>
    private UIWindow visiblePage;

    /// <summary>随原场景卸载的首页窗口。</summary>
    private UIWindow sceneScreen;

    /// <summary>场景首页原本所属的场景。</summary>
    private Scene sceneScreenOwner;

    /// <summary>打开新页面时，被它暂时覆盖的上一页。</summary>
    private readonly Dictionary<UIWindow, UIWindow> coveredPages = new();

    /// <summary>按优先级排列的UI层级，CloseTopUI会从上到下检查。</summary>
    private static readonly UILayer[] ClosePriority =
    {
        UILayer.Toast,
        UILayer.Popup,
        UILayer.Modal,
        UILayer.Screen
    };

    #endregion

    #region 生命周期与实例获取

    /// <summary>UI管理器跨场景保留。</summary>
    protected override bool PersistAcrossScenes => true;

    /// <summary>初始化全局UI根节点、栈和默认注册表。</summary>
    protected override void Awake()
    {
        base.Awake();
        if (Instance != this)
            return;

        // 场景内的重复UIManager会被单例销毁；只为真正存活的实例创建输入事件系统。
        if (GetComponent<EventSystem>() == null)
            gameObject.AddComponent<EventSystem>();
        if (GetComponent<StandaloneInputModule>() == null)
            gameObject.AddComponent<StandaloneInputModule>();

        uiRoot = GetComponent<UIRoot>();
        if (uiRoot == null)
            uiRoot = gameObject.AddComponent<UIRoot>();
        uiRoot.EnsureReady();

        foreach (UILayer layer in Enum.GetValues(typeof(UILayer)))
            stacks[layer] = new UIStack();

        if (registry == null)
            registry = Resources.Load<UIRegistry>("UI/UIRegistry");

        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    /// <summary>注销场景事件并关闭所有仍在运行的窗口。</summary>
    protected override void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        base.OnDestroy();
    }

    /// <summary>
    /// 获取现有UI管理器；不存在时创建全局管理器。
    /// </summary>
    /// <returns>可用的UI管理器实例。</returns>
    public static UIManager GetOrCreate()
    {
        if (Instance != null)
            return Instance;

        UIManager existing = FindObjectOfType<UIManager>();
        if (existing != null)
            return existing;

        GameObject prefab = Resources.Load<GameObject>("UI/UIManager");
        if (prefab != null)
        {
            UIManager prefabInstance = Instantiate(prefab).GetComponent<UIManager>();
            if (prefabInstance != null)
                return prefabInstance;
        }

        return new GameObject(nameof(UIManager)).AddComponent<UIManager>();
    }

    /// <summary>运行时替换UI注册表，便于测试和后续资源提供器接入。</summary>
    /// <param name="newRegistry">新的UI注册表。</param>
    public static void SetRegistry(UIRegistry newRegistry)
    {
        GetOrCreate().registry = newRegistry;
    }

    /// <summary>登记当前场景自带的首页，并在原场景卸载时释放它。</summary>
    /// <param name="window">已显示的场景首页。</param>
    /// <param name="ownerScene">首页原本所属的场景。</param>
    public static void RegisterSceneScreen(UIWindow window, Scene ownerScene)
    {
        if (window != null)
        {
            UIManager manager = GetOrCreate();
            manager.visiblePage = window;
            manager.sceneScreen = window;
            manager.sceneScreenOwner = ownerScene;
        }
    }

    #endregion

    #region 统一打开与关闭

    /// <summary>
    /// 按Key打开指定UI；具体预制体和层级由注册表决定。
    /// </summary>
    /// <param name="key">注册表中的UI Key。</param>
    /// <param name="data">传递给窗口的业务数据，可为空。</param>
    /// <returns>打开或复用的窗口实例；配置无效时返回null。</returns>
    public static UIWindow OpenUI(string key, object data = null)
    {
        return GetOrCreate().OpenInternal(key, data);
    }

    /// <summary>按Key关闭当前最上层的对应窗口。</summary>
    /// <param name="key">注册表中的UI Key。</param>
    /// <returns>找到并开始关闭窗口时为true。</returns>
    public static bool CloseUI(string key)
    {
        return GetOrCreate().CloseByKey(key);
    }

    /// <summary>关闭指定窗口实例。</summary>
    /// <param name="window">需要关闭的窗口。</param>
    /// <returns>找到并开始关闭窗口时为true。</returns>
    public static bool CloseUI(UIWindow window)
    {
        return GetOrCreate().CloseWindow(window);
    }

    /// <summary>
    /// 关闭当前最高优先级层级的栈顶窗口。
    /// </summary>
    /// <returns>找到并开始关闭栈顶窗口时为true。</returns>
    public static bool CloseTopUI()
    {
        return GetOrCreate().CloseTopInternal();
    }

    /// <summary>关闭所有符合条件的非HUD窗口。</summary>
    /// <param name="includeScreen">是否同时关闭Screen层窗口。</param>
    public static void CloseAllUI(bool includeScreen = true)
    {
        GetOrCreate().CloseAllInternal(includeScreen);
    }

    /// <summary>获取当前指定Key最上层的打开窗口。</summary>
    /// <param name="key">注册表中的UI Key。</param>
    /// <returns>当前窗口；不存在时返回null。</returns>
    public static UIWindow GetOpenUI(string key)
    {
        return GetOrCreate().GetActiveWindow(key);
    }

    /// <summary>将全局过渡层淡入白色。</summary>
    /// <param name="duration">动画时长，单位为秒。</param>
    /// <param name="onComplete">动画完成后的回调，可为空。</param>
    public static void FadeToWhite(float duration, Action onComplete = null)
    {
        GetOrCreate().uiRoot.Transition.FadeTo(Color.white, duration, onComplete);
    }

    /// <summary>将全局过渡层从白色淡出到透明。</summary>
    /// <param name="duration">动画时长，单位为秒。</param>
    /// <param name="onComplete">动画完成后的回调，可为空。</param>
    public static void FadeFromWhite(float duration, Action onComplete = null)
    {
        GetOrCreate().uiRoot.Transition.FadeFrom(Color.white, duration, onComplete);
    }

    /// <summary>立即设置全局白场透明度。</summary>
    /// <param name="alpha">目标透明度，范围为0到1。</param>
    public static void SetWhiteTransition(float alpha)
    {
        GetOrCreate().uiRoot.Transition.SetImmediate(Color.white, alpha);
    }

    #endregion

    #region 窗口实例管理

    /// <summary>按注册表配置创建或复用窗口。</summary>
    /// <param name="key">注册表中的UI Key。</param>
    /// <param name="data">传递给窗口的数据。</param>
    /// <returns>打开或复用的窗口实例。</returns>
    private UIWindow OpenInternal(string key, object data)
    {
        if (registry == null || !registry.TryGet(key, out UIRegistration registration))
        {
            Debug.LogError($"未找到UI注册项：{key}");
            return null;
        }

        if (registration.Prefab == null)
        {
            Debug.LogError($"UI注册项缺少预制体：{key}", registry);
            return null;
        }

        UIWindow activeWindow = GetActiveWindow(key);
        if (registration.InstanceMode == UIInstanceMode.Reuse && activeWindow != null)
        {
            BringToTop(activeWindow);
            activeWindow.NotifyFocused(data);
            return activeWindow;
        }

        if (registration.InstanceMode == UIInstanceMode.Replace)
            CloseByKey(key);

        UIWindow window = null;
        if (registration.CacheInstance && registration.InstanceMode != UIInstanceMode.NewInstance)
            cachedWindows.TryGetValue(key, out window);

        if (window == null)
        {
            GameObject instance = Instantiate(registration.Prefab, uiRoot.GetLayer(registration.Layer));
            window = instance.GetComponent<UIWindow>();
            if (window == null)
            {
                Debug.LogError($"UI预制体必须挂载UIWindow组件：{key}", instance);
                Destroy(instance);
                return null;
            }

            window.Configure(key, registration, this);
            if (registration.CacheInstance && registration.InstanceMode != UIInstanceMode.NewInstance)
                cachedWindows[key] = window;
        }

        RegisterActiveWindow(window);
        stacks[registration.Layer].Push(window);
        if (registration.Layer == UILayer.Screen || registration.Layer == UILayer.Modal)
        {
            if (visiblePage != null && visiblePage != window)
            {
                coveredPages[window] = visiblePage;
                UIAnimation previousAnimation = visiblePage.GetComponent<UIAnimation>();
                if (previousAnimation != null)
                    previousAnimation.PlayCoveredLeft();
            }

            visiblePage = window;
        }
        window.BeginOpen(data, null);
        return window;
    }

    /// <summary>关闭指定窗口，并在动画完成后更新栈和缓存状态。</summary>
    /// <param name="window">需要关闭的窗口。</param>
    /// <returns>窗口属于当前管理器且成功开始关闭时为true。</returns>
    internal bool CloseWindow(UIWindow window)
    {
        if (window == null || !IsManagedWindow(window) || window.State == UIWindowState.Closing)
            return false;

        if (visiblePage == window)
        {
            coveredPages.TryGetValue(window, out UIWindow previous);
            visiblePage = previous;
            if (previous != null)
            {
                UIAnimation previousAnimation = previous.GetComponent<UIAnimation>();
                if (previousAnimation != null)
                    previousAnimation.PlayRestoreFromLeft();
            }
        }

        window.BeginClose(() => OnWindowClosed(window));
        return true;
    }

    /// <summary>窗口关闭完成后的统一清理。</summary>
    /// <param name="window">已经完成关闭的窗口。</param>
    private void OnWindowClosed(UIWindow window)
    {
        if (window == null)
            return;

        coveredPages.Remove(window);

        stacks[window.Layer].Remove(window);
        if (activeWindows.TryGetValue(window.UIKey, out List<UIWindow> windows))
        {
            windows.Remove(window);
            if (windows.Count == 0)
                activeWindows.Remove(window.UIKey);
        }

        if (window.Registration == null || !window.Registration.CacheInstance
            || window.Registration.InstanceMode == UIInstanceMode.NewInstance)
        {
            Destroy(window.gameObject);
        }
    }

    /// <summary>注册当前打开窗口。</summary>
    /// <param name="window">需要登记的窗口。</param>
    private void RegisterActiveWindow(UIWindow window)
    {
        if (!activeWindows.TryGetValue(window.UIKey, out List<UIWindow> windows))
        {
            windows = new List<UIWindow>();
            activeWindows[window.UIKey] = windows;
        }

        if (!windows.Contains(window))
            windows.Add(window);
    }

    /// <summary>将窗口重新置于所属层级的栈顶。</summary>
    /// <param name="window">需要置顶的窗口。</param>
    private void BringToTop(UIWindow window)
    {
        stacks[window.Layer].Push(window);
        window.transform.SetAsLastSibling();
    }

    /// <summary>判断窗口是否由当前管理器创建和维护。</summary>
    /// <param name="window">需要检查的窗口。</param>
    /// <returns>窗口属于当前管理器时为true。</returns>
    private bool IsManagedWindow(UIWindow window)
    {
        return activeWindows.TryGetValue(window.UIKey, out List<UIWindow> windows) && windows.Contains(window);
    }

    #endregion

    #region 栈操作

    /// <summary>关闭指定Key对应的最上层窗口。</summary>
    /// <param name="key">注册表中的UI Key。</param>
    /// <returns>找到窗口并开始关闭时为true。</returns>
    private bool CloseByKey(string key)
    {
        UIWindow window = GetActiveWindow(key);
        return CloseWindow(window);
    }

    /// <summary>按照层级优先级关闭栈顶窗口。</summary>
    /// <returns>找到窗口并开始关闭时为true。</returns>
    private bool CloseTopInternal()
    {
        foreach (UILayer layer in ClosePriority)
        {
            if (!stacks.TryGetValue(layer, out UIStack stack))
                continue;

            stack.RemoveInvalid();
            UIWindow window = stack.PeekOpen();
            if (window != null)
                return CloseWindow(window);
        }

        return false;
    }

    /// <summary>关闭所有指定范围内的窗口。</summary>
    /// <param name="includeScreen">是否包含Screen层。</param>
    private void CloseAllInternal(bool includeScreen)
    {
        foreach (UIWindow window in GetAllActiveWindows().ToArray())
        {
            if (includeScreen || window.Layer != UILayer.Screen)
                CloseWindow(window);
        }
    }

    /// <summary>按Key获取当前最上层窗口。</summary>
    /// <param name="key">注册表中的UI Key。</param>
    /// <returns>最上层窗口；不存在时返回null。</returns>
    private UIWindow GetActiveWindow(string key)
    {
        if (!activeWindows.TryGetValue(key, out List<UIWindow> windows))
            return null;

        for (int index = windows.Count - 1; index >= 0; index--)
        {
            UIWindow window = windows[index];
            if (window != null && window.State != UIWindowState.Closed)
                return window;
        }

        return null;
    }

    /// <summary>枚举所有当前仍有效的窗口实例。</summary>
    /// <returns>当前活动窗口集合。</returns>
    private IEnumerable<UIWindow> GetAllActiveWindows()
    {
        return activeWindows.Values.SelectMany(windows => windows).Where(window => window != null);
    }

    #endregion

    #region 场景切换

    /// <summary>场景切换时关闭注册项标记为关闭的窗口。</summary>
    /// <param name="scene">新加载完成的场景。</param>
    /// <param name="mode">场景加载模式。</param>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        foreach (UIWindow window in GetAllActiveWindows().ToArray())
        {
            if (window.Registration != null && window.Registration.CloseOnSceneChange)
                CloseWindow(window);
        }
    }

    /// <summary>原场景卸载后清理被挂到常驻Canvas的场景首页。</summary>
    /// <param name="scene">本次卸载的场景。</param>
    private void OnSceneUnloaded(Scene scene)
    {
        if (sceneScreen == null || scene != sceneScreenOwner)
            return;

        UIWindow oldScreen = sceneScreen;
        sceneScreen = null;
        sceneScreenOwner = default(Scene);
        if (visiblePage == oldScreen)
            visiblePage = null;

        foreach (UIWindow window in coveredPages.Where(pair => pair.Value == oldScreen).Select(pair => pair.Key).ToArray())
            coveredPages.Remove(window);

        Destroy(oldScreen.gameObject);
    }

    #endregion
}
