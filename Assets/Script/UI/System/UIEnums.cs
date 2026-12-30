using UnityEngine;

#region 窗口配置与状态

/// <summary>
/// UI系统基础枚举
/// - 统一描述界面所在层级、实例策略、生命周期状态与动画样式。
/// </summary>
public enum UILayer
{
    /// <summary>普通页面层，同一时间可以保留页面栈。</summary>
    Screen = 0,

    /// <summary>模态窗口层，用于设置、确认框等需要阻断下层输入的界面。</summary>
    Modal = 10,

    /// <summary>浮层层，用于下拉框、提示框和临时交互面板。</summary>
    Popup = 20,

    /// <summary>消息层，用于气泡、通知和短时提示。</summary>
    Toast = 30
}

/// <summary>
/// 窗口实例策略
/// - 规定重复打开时复用、新建或替换窗口
/// </summary>
public enum UIInstanceMode
{
    /// <summary>同一Key只保留一个实例，重复打开时复用现有界面。</summary>
    Reuse = 0,

    /// <summary>每次打开都创建新实例，适用于可并存的消息或提示。</summary>
    NewInstance = 1,

    /// <summary>打开新实例前关闭同Key的现有实例。</summary>
    Replace = 2
}

/// <summary>
/// 窗口生命周期状态
/// - 标记窗口打开、遮盖和关闭过程
/// </summary>
public enum UIWindowState
{
    /// <summary>窗口尚未打开。</summary>
    Closed = 0,

    /// <summary>窗口正在执行打开动画。</summary>
    Opening = 1,

    /// <summary>窗口已经打开并接收交互。</summary>
    Open = 2,

    /// <summary>窗口正在执行关闭动画。</summary>
    Closing = 3
}

/// <summary>
/// 窗口动画类型
/// - 配置窗口入场或退场的过渡样式
/// </summary>
public enum UIAnimationStyle
{
    /// <summary>不执行动画，直接切换可见状态。</summary>
    None = 0,

    /// <summary>仅执行透明度渐变。</summary>
    Fade = 1,

    /// <summary>仅执行缩放动画。</summary>
    Scale = 2,

    /// <summary>同时执行透明度和缩放动画。</summary>
    FadeScale = 3,

    /// <summary>从左侧滑入或滑出。</summary>
    SlideFromLeft = 4,

    /// <summary>从右侧滑入或滑出。</summary>
    SlideFromRight = 5,

    /// <summary>从上方滑入或滑出。</summary>
    SlideFromTop = 6,

    /// <summary>从下方滑入或滑出。</summary>
    SlideFromBottom = 7
}

#endregion
