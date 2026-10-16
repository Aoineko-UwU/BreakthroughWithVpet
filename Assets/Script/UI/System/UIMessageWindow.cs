using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// UI消息窗口
/// - 将UIMessageData渲染到消息预制体，并在显示时间结束后自动关闭。
/// </summary>
public sealed class UIMessageWindow : UIWindow
{
    #region Inspector配置

    /// <summary>消息文字组件。</summary>
    [Tooltip("消息预制体中用于显示文字的TMP组件。")]
    [SerializeField] private TMP_Text messageText;

    /// <summary>当调用方没有传入有效时长时使用的默认显示时间。</summary>
    [Tooltip("消息数据没有有效时长时使用的显示时间，单位为秒。")]
    [Min(0f)]
    [SerializeField] private float fallbackDuration = 2f;

    #endregion

    #region 运行时状态

    /// <summary>自动关闭协程。</summary>
    private Coroutine closeRoutine;

    #endregion

    #region 生命周期回调

    /// <summary>初始化消息文字并清理上一次的自动关闭计时。</summary>
    /// <param name="data">UIMessageData或普通字符串。</param>
    protected override void OnOpening(object data)
    {
        if (messageText == null)
            messageText = GetComponentInChildren<TMP_Text>(true);

        if (messageText == null)
        {
            Debug.LogError($"UI消息窗口缺少TMP文字组件：{name}", this);
            return;
        }

        UIMessageData messageData = data as UIMessageData;
        messageText.text = messageData != null ? messageData.Message : data?.ToString() ?? string.Empty;

        if (closeRoutine != null)
        {
            StopCoroutine(closeRoutine);
            closeRoutine = null;
        }
    }

    /// <summary>开始消息自动关闭计时。</summary>
    /// <param name="data">UIMessageData或普通字符串。</param>
    protected override void OnOpened(object data)
    {
        UIMessageData messageData = data as UIMessageData;
        float duration = messageData != null ? messageData.Duration : fallbackDuration;
        if (duration > 0f)
            closeRoutine = StartCoroutine(CloseAfterDelay(duration));
    }

    /// <summary>窗口关闭时停止自动关闭计时。</summary>
    protected override void OnClosed()
    {
        if (closeRoutine != null)
        {
            StopCoroutine(closeRoutine);
            closeRoutine = null;
        }
    }

    /// <summary>等待指定时长后关闭当前消息窗口。</summary>
    /// <param name="duration">等待时长，单位为秒。</param>
    /// <returns>控制自动关闭流程的协程迭代器。</returns>
    private IEnumerator CloseAfterDelay(float duration)
    {
        yield return new WaitForSecondsRealtime(duration);
        closeRoutine = null;
        CloseSelf();
    }

    #endregion
}
