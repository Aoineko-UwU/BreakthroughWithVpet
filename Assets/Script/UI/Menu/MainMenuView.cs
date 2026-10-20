using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 主菜单视图
/// - 只负责主菜单预制体内部的显示、淡入淡出和按钮交互状态，不处理游戏流程。
/// </summary>
public sealed class MainMenuView : MonoBehaviour
{
    #region 预制体引用

    /// <summary>主菜单标题图像。</summary>
    [Tooltip("主菜单预制体中的标题图像。")]
    [SerializeField] private Image titleImage;

    /// <summary>主菜单版本文字。</summary>
    [Tooltip("主菜单预制体中的版本文字。")]
    [SerializeField] private TMP_Text versionText;

    /// <summary>主菜单中的所有功能按钮。</summary>
    [Tooltip("主菜单预制体中的按钮集合，由视图统一控制淡入和交互。")]
    [SerializeField] private List<Button> menuButtons = new();

    #endregion

    #region 生命周期

    /// <summary>自动补齐预制体内部引用，避免控制器依赖场景层级路径。</summary>
    private void Awake()
    {
        ResolveReferences();
        SetTitleHidden();
    }

    /// <summary>初始化标题、版本文字和按钮的入场状态。</summary>
    public void Initialize()
    {
        ResolveReferences();
        SetTitleHidden();

        foreach (Button button in menuButtons)
        {
            if (button == null)
                continue;

            GetOrAddCanvasGroup(button).alpha = 0f;
            button.interactable = false;
        }

        SetButtonHoverEnabled(false);
        if (versionText != null)
            versionText.alpha = 0f;
    }

    /// <summary>页面销毁时释放其标题与按钮动画，防止常驻UI系统留下场景动画。</summary>
    private void OnDestroy()
    {
        if (titleImage != null)
        {
            titleImage.DOKill();
            titleImage.rectTransform.DOKill();
        }
        if (versionText != null)
            versionText.DOKill();
        foreach (Button button in menuButtons)
        {
            if (button != null)
                button.GetComponent<CanvasGroup>()?.DOKill();
        }
    }

    #endregion

    #region 入场与离场动画

    /// <summary>
    /// 播放标题、按钮和版本文字的主菜单入场动画。
    /// </summary>
    public void PlayIntro()
    {
        ResolveReferences();
        if (titleImage != null)
        {
            titleImage.color = new Color(1f, 1f, 1f, 0f);
            titleImage.fillAmount = 0f;
            titleImage.DOFade(1f, 2f);
            titleImage.DOFillAmount(1f, 1f).SetDelay(2.5f);
            titleImage.rectTransform.DORotate(new Vector3(0f, 0f, 3f), 1.8f)
                .SetDelay(3.8f)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo);
        }

        foreach (Button button in menuButtons)
            GetOrAddCanvasGroup(button)?.DOFade(1f, 2f).SetDelay(3.8f);

        versionText?.DOFade(1f, 2f).SetDelay(3.8f);
    }

    /// <summary>淡出主菜单内容，供进入游戏的流程动画调用。</summary>
    /// <param name="duration">淡出时长，单位为秒。</param>
    public void FadeOut(float duration)
    {
        foreach (Button button in menuButtons)
            GetOrAddCanvasGroup(button)?.DOFade(0f, duration);

        titleImage?.DOFade(0f, duration);
        versionText?.DOFade(0f, duration);
    }

    #endregion

    #region 按钮状态

    /// <summary>统一设置主菜单按钮的交互状态。</summary>
    /// <param name="isInteractable">是否允许按钮响应点击。</param>
    public void SetButtonsInteractable(bool isInteractable)
    {
        foreach (Button button in menuButtons)
        {
            if (button != null)
                button.interactable = isInteractable;
        }
    }

    /// <summary>统一设置主菜单按钮的悬停效果。</summary>
    /// <param name="isEnabled">是否启用悬停效果。</param>
    public void SetButtonHoverEnabled(bool isEnabled)
    {
        foreach (Button button in menuButtons)
        {
            ButtonHover hover = button == null ? null : button.GetComponent<ButtonHover>();
            if (hover != null)
                hover.isAllowUse = isEnabled;
        }
    }

    #endregion

    #region 引用解析

    /// <summary>将标题设置为入场动画开始前的隐藏状态。</summary>
    private void SetTitleHidden()
    {
        if (titleImage != null)
            titleImage.color = new Color(1f, 1f, 1f, 0f);
    }

    /// <summary>从主菜单预制体自身解析缺失引用。</summary>
    private void ResolveReferences()
    {
        if (titleImage == null)
            titleImage = transform.Find("SafeArea/Image_Title")?.GetComponent<Image>();

        if (versionText == null)
            versionText = transform.Find("SafeArea/Text_Version")?.GetComponent<TMP_Text>();

        if (menuButtons.Count == 0)
        {
            Transform menuRoot = transform.Find("SafeArea/01-Menu");
            if (menuRoot != null)
                menuButtons = menuRoot.GetComponentsInChildren<Button>(true).ToList();
        }
    }

    /// <summary>获取按钮上的CanvasGroup，没有时补齐用于淡入淡出。</summary>
    /// <param name="button">目标按钮。</param>
    /// <returns>按钮上的CanvasGroup；按钮为空时返回null。</returns>
    private static CanvasGroup GetOrAddCanvasGroup(Button button)
    {
        if (button == null)
            return null;

        CanvasGroup group = button.GetComponent<CanvasGroup>();
        return group != null ? group : button.gameObject.AddComponent<CanvasGroup>();
    }

    #endregion
}
