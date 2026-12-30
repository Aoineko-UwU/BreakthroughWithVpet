using System;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// UI统一动画组件
/// - 提供窗口打开、关闭的预设动画，并允许单个预制体覆盖默认表现。
/// </summary>
[DisallowMultipleComponent]
public sealed class UIAnimation : MonoBehaviour
{
    #region Inspector配置

    [Tooltip("与全屏遮罩分离的窗口内容，留空则移动根节点")]
    [SerializeField] private RectTransform motionRoot;

    /// <summary>打开时使用的动画样式。</summary>
    [Tooltip("窗口打开时使用的预设动画。")]
    [SerializeField] private UIAnimationStyle openStyle = UIAnimationStyle.FadeScale;

    /// <summary>关闭时使用的动画样式。</summary>
    [Tooltip("窗口关闭时使用的预设动画。")]
    [SerializeField] private UIAnimationStyle closeStyle = UIAnimationStyle.FadeScale;

    /// <summary>打开动画时长。</summary>
    [Tooltip("打开动画时长，单位为秒。")]
    [Min(0f)]
    [SerializeField] private float openDuration = 0.24f;

    /// <summary>关闭动画时长。</summary>
    [Tooltip("关闭动画时长，单位为秒。")]
    [Min(0f)]
    [SerializeField] private float closeDuration = 0.18f;

    /// <summary>缩放动画的初始比例。</summary>
    [Tooltip("缩放类动画的起始比例，建议保持在0.8到1之间。")]
    [Range(0.1f, 1f)]
    [SerializeField] private float closedScale = 0.96f;

    /// <summary>滑入动画的偏移量。</summary>
    [Tooltip("纵向滑动距离；横向滑动至少移动一个UI层宽度。")]
    [Min(0f)]
    [SerializeField] private float slideDistance = 80f;

    [Tooltip("打开动画的缓动曲线")]
    [SerializeField] private Ease openEase = Ease.OutQuart;

    [Tooltip("关闭动画的缓动曲线")]
    [SerializeField] private Ease closeEase = Ease.InQuad;

    #endregion

    #region 运行时状态

    /// <summary>当前动画序列。</summary>
    private Sequence currentSequence;

    /// <summary>窗口原始锚点位置。</summary>
    private Vector2 originalAnchoredPosition;

    /// <summary>预制体原有缩放，避免动画结束后改变设计尺寸。</summary>
    private Vector3 originalScale;

    /// <summary>根节点CanvasGroup。</summary>
    private CanvasGroup canvasGroup;

    /// <summary>根节点RectTransform。</summary>
    private RectTransform rectTransform;

    /// <summary>是否已经完成引用初始化。</summary>
    private bool initialized;

    #endregion

    #region 生命周期与控制

    /// <summary>初始化动画所需的UI组件引用。</summary>
    private void Awake()
    {
        EnsureInitialized();
    }

    /// <summary>窗口随场景或管理器销毁时终止仍在运行的动画。</summary>
    private void OnDestroy()
    {
        Kill();
    }

    /// <summary>先关闭射线再同步重置按钮，防止过渡途中短暂闪出悬停底图。</summary>
    private void LockInput()
    {
        canvasGroup.blocksRaycasts = false;
        canvasGroup.interactable = false;
        foreach (var item in GetComponentsInChildren<ButtonHover>(false)) item.ResetFeedback();
        var speech = GetComponentInChildren<CampSpeech>();
        if (speech) speech.Hide();
    }

    /// <summary>准备窗口的关闭初始状态。</summary>
    internal void PrepareForOpen()
    {
        EnsureInitialized();
        Kill();
        rectTransform.anchoredPosition = GetClosedPosition(openStyle);
        if (!motionRoot) rectTransform.localScale = GetClosedScale(openStyle);
        canvasGroup.alpha = openStyle == UIAnimationStyle.None ? 1f : 0f;
        LockInput();
    }

    /// <summary>
    /// 执行打开动画。
    /// </summary>
    /// <param name="onCompleted">动画结束回调。</param>
    internal void PlayOpen(Action onCompleted)
    {
        EnsureInitialized();
        Play(openStyle, openDuration, openEase, true, onCompleted);
    }

    /// <summary>
    /// 执行关闭动画。
    /// </summary>
    /// <param name="onCompleted">动画结束回调。</param>
    internal void PlayClose(Action onCompleted)
    {
        EnsureInitialized();
        LockInput();
        Play(closeStyle, closeDuration, closeEase, false, onCompleted);
    }

    /// <summary>停止当前动画并清理DOTween序列。</summary>
    internal void Kill()
    {
        if (currentSequence != null)
        {
            currentSequence.Kill();
            currentSequence = null;
        }
    }

    /// <summary>将被新页面覆盖的窗口向左移出并淡出。</summary>
    internal void PlayCoveredLeft()
    {
        EnsureInitialized();
        Kill();
        LockInput();
        currentSequence = DOTween.Sequence().SetUpdate(true);
        currentSequence.Join(rectTransform.DOAnchorPos(originalAnchoredPosition + Vector2.left * GetScreenWidth(), 0.32f));
        currentSequence.Join(canvasGroup.DOFade(0f, 0.32f));
        currentSequence.SetEase(Ease.InOutCubic).OnComplete(() => currentSequence = null);
    }

    /// <summary>将被覆盖的窗口从左侧移回并淡入。</summary>
    internal void PlayRestoreFromLeft()
    {
        EnsureInitialized();
        Kill();
        rectTransform.anchoredPosition = originalAnchoredPosition + Vector2.left * GetScreenWidth();
        canvasGroup.alpha = 0f;
        LockInput();
        currentSequence = DOTween.Sequence().SetUpdate(true);
        currentSequence.Join(rectTransform.DOAnchorPos(originalAnchoredPosition, 0.32f));
        currentSequence.Join(canvasGroup.DOFade(1f, 0.32f));
        currentSequence.SetEase(Ease.OutCubic).OnComplete(() =>
        {
            currentSequence = null;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        });
    }

    #endregion

    #region 动画实现

    /// <summary>初始化根节点动画引用。</summary>
    private void EnsureInitialized()
    {
        if (initialized)
            return;

        rectTransform = motionRoot ? motionRoot : GetComponent<RectTransform>();
        if (rectTransform == null)
            rectTransform = gameObject.AddComponent<RectTransform>();

        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
            canvasGroup = gameObject.AddComponent<CanvasGroup>();

        originalAnchoredPosition = rectTransform.anchoredPosition;
        originalScale = rectTransform.localScale;
        initialized = true;
    }

    /// <summary>根据样式创建并播放打开或关闭序列。</summary>
    /// <param name="style">动画样式。</param>
    /// <param name="duration">动画时长。</param>
    /// <param name="ease">缓动方式。</param>
    /// <param name="opening">是否为打开动画。</param>
    /// <param name="onCompleted">动画结束回调。</param>
    private void Play(UIAnimationStyle style, float duration, Ease ease, bool opening, Action onCompleted)
    {
        Kill();
        if (style == UIAnimationStyle.None || duration <= 0f)
        {
            ApplyFinalState(style, opening);
            onCompleted?.Invoke();
            return;
        }

        Vector2 targetPosition = opening ? originalAnchoredPosition : GetClosedPosition(style);
        Vector3 targetScale = opening ? originalScale : GetClosedScale(style);
        float targetAlpha = opening ? 1f : 0f;

        currentSequence = DOTween.Sequence().SetUpdate(true);
        if (style == UIAnimationStyle.Fade || style == UIAnimationStyle.FadeScale
            || style == UIAnimationStyle.SlideFromLeft || style == UIAnimationStyle.SlideFromRight
            || style == UIAnimationStyle.SlideFromTop || style == UIAnimationStyle.SlideFromBottom)
            currentSequence.Join(canvasGroup.DOFade(targetAlpha, duration));

        if (style == UIAnimationStyle.Scale || style == UIAnimationStyle.FadeScale)
            currentSequence.Join(rectTransform.DOScale(targetScale, duration));

        if (IsSlide(style))
        {
            // 遮罩跟随根节点透明度，先铺满屏幕。只让内容在安全区内平移。
            float delay = motionRoot && opening ? .08f : 0;
            currentSequence.Insert(delay, rectTransform.DOAnchorPos(targetPosition, duration).SetEase(ease));
        }

        currentSequence.SetEase(IsSlide(style) ? Ease.Linear : ease).OnComplete(() =>
        {
            currentSequence = null;
            ApplyFinalState(style, opening);
            onCompleted?.Invoke();
        });
    }

    /// <summary>应用动画结束后的稳定状态，避免浮点误差累积。</summary>
    /// <param name="style">动画样式。</param>
    /// <param name="opening">是否为打开结束状态。</param>
    private void ApplyFinalState(UIAnimationStyle style, bool opening)
    {
        rectTransform.anchoredPosition = opening ? originalAnchoredPosition : GetClosedPosition(style);
        if (!motionRoot) rectTransform.localScale = opening ? originalScale : GetClosedScale(style);
        canvasGroup.alpha = opening ? 1f : 0f;
        canvasGroup.interactable = opening;
        canvasGroup.blocksRaycasts = opening;
    }

    /// <summary>返回指定样式对应的关闭位置。</summary>
    /// <param name="style">动画样式。</param>
    /// <returns>关闭状态下的锚点位置。</returns>
    private Vector2 GetClosedPosition(UIAnimationStyle style)
    {
        Vector2 offset = Vector2.zero;
        switch (style)
        {
            case UIAnimationStyle.SlideFromLeft:
                offset = Vector2.left * GetScreenWidth();
                break;
            case UIAnimationStyle.SlideFromRight:
                offset = Vector2.right * GetScreenWidth();
                break;
            case UIAnimationStyle.SlideFromTop:
                offset = Vector2.up * slideDistance;
                break;
            case UIAnimationStyle.SlideFromBottom:
                offset = Vector2.down * slideDistance;
                break;
        }

        return originalAnchoredPosition + offset;
    }

    /// <summary>返回指定样式对应的关闭缩放。</summary>
    /// <param name="style">动画样式。</param>
    /// <returns>关闭状态下的局部缩放。</returns>
    private Vector3 GetClosedScale(UIAnimationStyle style)
    {
        return style == UIAnimationStyle.Scale || style == UIAnimationStyle.FadeScale
            ? originalScale * closedScale
            : originalScale;
    }

    /// <summary>返回所属UI层的宽度，作为横向进退场距离。</summary>
    /// <returns>至少为配置滑动距离的UI坐标宽度。</returns>
    private float GetScreenWidth()
    {
        RectTransform parent = rectTransform.parent as RectTransform;
        return parent != null ? Mathf.Max(slideDistance, parent.rect.width) : slideDistance;
    }

    /// <summary>判断指定样式是否包含位移动画。</summary>
    /// <param name="style">动画样式。</param>
    /// <returns>样式包含位移动画时为true。</returns>
    private static bool IsSlide(UIAnimationStyle style)
    {
        return style == UIAnimationStyle.SlideFromLeft || style == UIAnimationStyle.SlideFromRight
            || style == UIAnimationStyle.SlideFromTop || style == UIAnimationStyle.SlideFromBottom;
    }

    #endregion
}
