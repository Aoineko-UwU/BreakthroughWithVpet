using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#region 指针交互与复位

/// <summary>
/// 按钮指针反馈
/// - 为鼠标和触屏提供缩放反馈，窗口切换时可立即复位
/// </summary>
[RequireComponent(typeof(Button))]
public sealed class ButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler
{
    /// <summary>接收交互的按钮</summary>
    private Button button;
    /// <summary>无反馈时的原始缩放</summary>
    private Vector3 rest;
    /// <summary>当前缩放补间</summary>
    private Tween tween;

    /// <summary>缓存按钮和预制体初始比例</summary>
    private void Awake()
    {
        button = GetComponent<Button>();
        rest = transform.localScale;
    }

    /// <summary>可交互时播放桌面端悬停音效并放大</summary>
    /// <param name="e">本次指针事件</param>
    public void OnPointerEnter(PointerEventData e)
    {
        if (DisplayOptions.Mobile || !button.IsInteractable()) return;
        if (AudioManager.Instance) AudioManager.Instance.PlaySound("button_hover");
        Scale(1.025f);
    }
    /// <summary>指针移出后还原尺寸</summary>
    /// <param name="e">本次指针事件</param>
    public void OnPointerExit(PointerEventData e) => Scale(1);
    /// <summary>按下可用按钮时缩小</summary>
    /// <param name="e">本次指针事件</param>
    public void OnPointerDown(PointerEventData e)
    {
        if (button.IsInteractable()) Scale(.962f);
    }
    /// <summary>释放按钮后还原尺寸</summary>
    /// <param name="e">本次指针事件</param>
    public void OnPointerUp(PointerEventData e) => Scale(1);

    /// <summary>中止上一次补间并向原始尺寸的指定倍率过渡</summary>
    /// <param name="amount">相对于初始大小的缩放倍率</param>
    private void Scale(float amount)
    {
        tween?.Kill();
        tween = transform.DOScale(rest * amount, .12f).SetEase(Ease.OutCubic).SetUpdate(true).OnKill(() => tween = null);
    }

    /// <summary>窗口退场前同步清掉选中、按下、悬停和颜色过渡。</summary>
    public void ResetFeedback()
    {
        if (!button) return;
        tween?.Kill();
        transform.localScale = rest;
        var events = EventSystem.current;
        if (events && events.currentSelectedGameObject == gameObject && !events.alreadySelecting)
            events.SetSelectedGameObject(null);
        button.OnPointerExit(null);
        if (events) button.OnPointerUp(new PointerEventData(events));
        if (button.targetGraphic && button.transition == Selectable.Transition.ColorTint)
            button.targetGraphic.CrossFadeColor(button.colors.normalColor * button.colors.colorMultiplier, 0, true, true);
    }

    /// <summary>停止补间并为下次显示复位</summary>
    private void OnDisable()
    {
        tween?.Kill();
        transform.localScale = rest;
    }
}

#endregion
