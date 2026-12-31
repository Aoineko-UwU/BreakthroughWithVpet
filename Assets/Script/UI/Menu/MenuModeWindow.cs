using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 模式选择
/// - 只给可玩的教学卡绑定入口，等待窗口关闭后再出发
/// </summary>
public sealed class MenuModeWindow : UIWindow
{
    #region 模式选择

    [SerializeField, Tooltip("新手教程卡片")] private Button tutorial;
    [SerializeField, Tooltip("首次进入教学前显示的推荐标记")] private GameObject recommendation;
    /// <summary>按下教学卡后等待关闭的出发操作</summary>
    private Action depart;

    /// <summary>绑定唯一可用的模式</summary>
    protected override void Awake()
    {
        base.Awake();
        tutorial.onClick.AddListener(ChooseTutorial);
    }

    /// <summary>每次打开重新检查首次推荐</summary>
    /// <param name="data">主菜单传入的出发操作</param>
    protected override void OnOpening(object data)
    {
        recommendation.SetActive(!TutorialProgress.Entered);
        tutorial.interactable = data is Action;
    }

    /// <summary>关闭或返回时不触发出发操作</summary>
    private void ChooseTutorial()
    {
        if (State != UIWindowState.Open || depart != null) return;
        depart = OpenData as Action;
        AudioManager.Instance.PlaySound("button_click");
        CloseSelf();
    }

    /// <summary>收起遮罩后开始起飞</summary>
    protected override void OnClosed()
    {
        var start = depart;
        depart = null;
        start?.Invoke();
    }

    #endregion
}
