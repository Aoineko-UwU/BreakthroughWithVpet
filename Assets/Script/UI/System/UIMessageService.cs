using UnityEngine;

/// <summary>
/// UI消息类型
/// - 区分短时气泡、普通提示和需要重点展示的通知。
/// </summary>
public enum UIMessageType
{
    /// <summary>短时气泡消息。</summary>
    Toast = 0,

    /// <summary>普通提示消息。</summary>
    Tip = 1,

    /// <summary>需要重点展示的通知消息。</summary>
    Notice = 2
}

/// <summary>
/// UI消息数据
/// - 作为UIManager打开消息预制体时传递的统一数据对象。
/// </summary>
public sealed class UIMessageData
{
    /// <summary>需要显示的文字。</summary>
    public string Message { get; }

    /// <summary>消息类型。</summary>
    public UIMessageType Type { get; }

    /// <summary>显示时长，单位为秒。</summary>
    public float Duration { get; }

    /// <summary>
    /// 创建一条UI消息。
    /// </summary>
    /// <param name="message">需要显示的文字。</param>
    /// <param name="type">消息类型。</param>
    /// <param name="duration">显示时长，必须大于等于0。</param>
    public UIMessageData(string message, UIMessageType type, float duration)
    {
        Message = message ?? string.Empty;
        Type = type;
        Duration = Mathf.Max(0f, duration);
    }
}

/// <summary>
/// UI消息服务
/// - 提供统一的气泡、提示和通知调用入口，不让业务脚本直接查找消息预制体。
/// </summary>
public static class UIMessageService
{
    #region 默认配置

    /// <summary>默认Toast注册Key。</summary>
    public const string DefaultToastKey = "Toast";

    /// <summary>默认Toast显示时长。</summary>
    private const float DefaultToastDuration = 2f;

    #endregion

    #region 消息调用

    /// <summary>
    /// 显示一条短时气泡消息。
    /// </summary>
    /// <param name="message">需要显示的文字。</param>
    /// <param name="duration">显示时长，单位为秒。</param>
    /// <returns>打开的消息窗口；未注册Toast时返回null。</returns>
    public static UIWindow ShowToast(string message, float duration = DefaultToastDuration)
    {
        return Show(DefaultToastKey, message, UIMessageType.Toast, duration);
    }

    /// <summary>
    /// 显示指定类型的消息窗口。
    /// </summary>
    /// <param name="key">消息窗口在UI注册表中的Key。</param>
    /// <param name="message">需要显示的文字。</param>
    /// <param name="type">消息类型。</param>
    /// <param name="duration">显示时长，单位为秒。</param>
    /// <returns>打开的消息窗口；注册无效时返回null。</returns>
    public static UIWindow Show(string key, string message, UIMessageType type, float duration)
    {
        if (string.IsNullOrWhiteSpace(key))
            return null;

        UIMessageData data = new UIMessageData(message, type, duration);
        return UIManager.OpenUI(key, data);
    }

    #endregion
}
