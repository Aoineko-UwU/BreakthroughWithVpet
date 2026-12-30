using System;
using UnityEngine;

/// <summary>
/// UI窗口基类
/// - 统一承载界面生命周期、打开数据和动画协调，具体界面只实现自身内容逻辑。
/// </summary>
[RequireComponent(typeof(RectTransform))]
public abstract class UIWindow : MonoBehaviour
{
    #region 运行时状态

    /// <summary>当前窗口所属的UI Key。</summary>
    public string UIKey { get; private set; }

    /// <summary>当前窗口所属的UI层级。</summary>
    public UILayer Layer { get; private set; }

    /// <summary>当前窗口生命周期状态。</summary>
    public UIWindowState State { get; private set; } = UIWindowState.Closed;

    /// <summary>本次打开传入的业务数据。</summary>
    protected object OpenData { get; private set; }

    /// <summary>窗口使用的注册配置。</summary>
    internal UIRegistration Registration { get; private set; }

    /// <summary>负责管理当前窗口的UI管理器。</summary>
    private UIManager owner;

    /// <summary>窗口动画组件。</summary>
    private UIAnimation uiAnimation;

    /// <summary>窗口交互状态组件。</summary>
    private CanvasGroup canvasGroup;

    #endregion

    #region 生命周期入口

    /// <summary>初始化窗口的可选动画和交互组件。</summary>
    protected virtual void Awake()
    {
        uiAnimation = GetComponent<UIAnimation>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    /// <summary>
    /// 开始打开窗口并执行统一动画。
    /// </summary>
    /// <param name="data">传递给窗口业务逻辑的数据。</param>
    /// <param name="onCompleted">打开动画结束回调。</param>
    internal void BeginOpen(object data, Action onCompleted)
    {
        OpenData = data;
        State = UIWindowState.Opening;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        uiAnimation?.PrepareForOpen();
        OnOpening(data);

        if (uiAnimation == null)
        {
            CompleteOpen(onCompleted);
            return;
        }

        uiAnimation.PlayOpen(() => CompleteOpen(onCompleted));
    }

    /// <summary>
    /// 开始关闭窗口并执行统一动画。
    /// </summary>
    /// <param name="onCompleted">关闭动画结束回调。</param>
    internal void BeginClose(Action onCompleted)
    {
        if (State == UIWindowState.Closed || State == UIWindowState.Closing)
            return;

        State = UIWindowState.Closing;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        OnClosing();

        if (uiAnimation == null)
        {
            CompleteClose(onCompleted);
            return;
        }

        uiAnimation.PlayClose(() => CompleteClose(onCompleted));
    }

    /// <summary>更新打开参数，将窗口置于同层末尾并触发聚焦回调</summary>
    /// <param name="data">本次打开窗口时传入的参数</param>
    internal void NotifyFocused(object data)
    {
        OpenData = data;
        transform.SetAsLastSibling();
        OnFocused(data);
    }

    /// <summary>完成打开流程并恢复窗口交互。</summary>
    /// <param name="onCompleted">打开动画结束回调。</param>
    private void CompleteOpen(Action onCompleted)
    {
        State = UIWindowState.Open;
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
        OnOpened(OpenData);
        onCompleted?.Invoke();
    }

    /// <summary>完成关闭流程并隐藏窗口。</summary>
    /// <param name="onCompleted">关闭动画结束回调。</param>
    private void CompleteClose(Action onCompleted)
    {
        State = UIWindowState.Closed;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        gameObject.SetActive(false);
        OnClosed();
        // 缓存窗口不应继续持有本次打开参数中的场景对象或回调。
        OpenData = null;
        onCompleted?.Invoke();
    }

    #endregion

    #region 生命周期回调

    /// <summary>由UIManager注入窗口运行时配置。</summary>
    /// <param name="key">窗口注册Key。</param>
    /// <param name="registration">窗口注册配置。</param>
    /// <param name="manager">负责管理窗口的UIManager。</param>
    internal void Configure(string key, UIRegistration registration, UIManager manager)
    {
        UIKey = key;
        Registration = registration;
        Layer = registration.Layer;
        owner = manager;
    }

    /// <summary>打开动画开始前调用，适合刷新界面状态。</summary>
    /// <param name="data">本次打开传入的数据。</param>
    protected virtual void OnOpening(object data) { }

    /// <summary>打开动画完成后调用，适合开始交互逻辑。</summary>
    /// <param name="data">本次打开传入的数据。</param>
    protected virtual void OnOpened(object data) { }

    /// <summary>关闭动画开始前调用，适合停止界面逻辑。</summary>
    protected virtual void OnClosing() { }

    /// <summary>窗口完全隐藏后调用，适合清理临时状态。</summary>
    protected virtual void OnClosed() { }

    /// <summary>窗口被重复打开或重新取得焦点时调用。</summary>
    /// <param name="data">本次打开传入的数据。</param>
    protected virtual void OnFocused(object data) { }

    /// <summary>请求关闭当前窗口，供窗口内部按钮使用。</summary>
    protected void CloseSelf()
    {
        if (owner != null)
            owner.CloseWindow(this);
    }

    #endregion
}
