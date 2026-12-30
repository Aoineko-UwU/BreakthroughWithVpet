using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 全局UI过渡层
/// - 负责跨场景的全屏颜色过渡，避免各场景重复维护白场图像。
/// </summary>
public sealed class UITransition : MonoBehaviour
{
    #region 运行时引用

    /// <summary>用于显示过渡颜色的全屏图像。</summary>
    private Image transitionImage;

    /// <summary>当前正在播放的过渡动画。</summary>
    private Tween currentTween;

    #endregion

    #region 初始化

    /// <summary>缓存全屏图像并确保该过渡层会拦截底层UI输入。</summary>
    private void Awake()
    {
        transitionImage = GetComponent<Image>();
        if (transitionImage == null)
            transitionImage = gameObject.AddComponent<Image>();

        transitionImage.raycastTarget = true;
    }

    /// <summary>准备全屏过渡图像，并设置初始颜色与透明度。</summary>
    /// <param name="image">由UI根节点创建的全屏图像。</param>
    /// <param name="initialColor">过渡层的初始颜色。</param>
    /// <param name="initialAlpha">过渡层的初始透明度。</param>
    public void Initialize(Image image, Color initialColor, float initialAlpha)
    {
        transitionImage = image != null ? image : GetComponent<Image>();
        if (transitionImage == null)
            transitionImage = gameObject.AddComponent<Image>();

        transitionImage.raycastTarget = true;
        SetImmediate(initialColor, initialAlpha);
    }

    #endregion

    #region 过渡控制

    /// <summary>立即设置过渡层颜色和透明度，并停止当前动画。</summary>
    /// <param name="color">目标颜色。</param>
    /// <param name="alpha">目标透明度，范围为0到1。</param>
    public void SetImmediate(Color color, float alpha)
    {
        currentTween?.Kill();
        currentTween = null;
        if (transitionImage == null)
            return;

        color.a = Mathf.Clamp01(alpha);
        transitionImage.color = color;
        transitionImage.enabled = color.a > 0f;
    }

    /// <summary>将过渡层淡入到指定颜色。</summary>
    /// <param name="color">目标颜色。</param>
    /// <param name="duration">动画时长，单位为秒。</param>
    /// <param name="onComplete">动画完成后的回调，可为空。</param>
    public void FadeTo(Color color, float duration, Action onComplete = null)
    {
        FadeToAlpha(color, 1f, duration, onComplete);
    }

    /// <summary>将过渡层从指定颜色淡出到透明。</summary>
    /// <param name="color">过渡颜色。</param>
    /// <param name="duration">动画时长，单位为秒。</param>
    /// <param name="onComplete">动画完成后的回调，可为空。</param>
    public void FadeFrom(Color color, float duration, Action onComplete = null)
    {
        if (transitionImage == null)
            return;

        color.a = 1f;
        transitionImage.color = color;
        transitionImage.enabled = true;
        FadeToAlpha(color, 0f, duration, onComplete);
    }

    /// <summary>将过渡层淡入到指定透明度。</summary>
    /// <param name="color">目标颜色。</param>
    /// <param name="alpha">目标透明度，范围为0到1。</param>
    /// <param name="duration">动画时长，单位为秒。</param>
    /// <param name="onComplete">动画完成后的回调，可为空。</param>
    private void FadeToAlpha(Color color, float alpha, float duration, Action onComplete)
    {
        if (transitionImage == null)
            return;

        currentTween?.Kill();
        transitionImage.enabled = true;
        // 复用过渡层时保留当前透明度，并应用这次过渡指定的颜色。
        color.a = transitionImage.color.a;
        transitionImage.color = color;
        float targetAlpha = Mathf.Clamp01(alpha);
        currentTween = transitionImage.DOFade(targetAlpha, Mathf.Max(0f, duration))
            .SetUpdate(true)
            .OnComplete(() =>
            {
                currentTween = null;
                transitionImage.enabled = targetAlpha > 0f;
                onComplete?.Invoke();
            });
    }

    #endregion
}
