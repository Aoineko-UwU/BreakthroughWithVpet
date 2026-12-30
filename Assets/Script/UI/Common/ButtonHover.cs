using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>保持按钮文字和选中色不变，只在指针与触屏操作时做小幅反馈。</summary>
[RequireComponent(typeof(Button))]
public sealed class ButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler
{
    private Button button;
    private Vector3 rest;
    private Tween tween;

    private void Awake()
    {
        button = GetComponent<Button>();
        rest = transform.localScale;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (DisplayOptions.Mobile || !button.IsInteractable()) return;
        if (AudioManager.Instance) AudioManager.Instance.PlaySound("button_hover");
        Scale(1.025f);
    }
    public void OnPointerExit(PointerEventData e) => Scale(1);
    public void OnPointerDown(PointerEventData e)
    {
        if (button.IsInteractable()) Scale(.962f);
    }
    public void OnPointerUp(PointerEventData e) => Scale(1);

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

    private void OnDisable()
    {
        tween?.Kill();
        transform.localScale = rest;
    }
}
