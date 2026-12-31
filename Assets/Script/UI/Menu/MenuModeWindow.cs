using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 营地冒险入口
/// - 首次询问与两种正式模式共用同一窗口，教学重玩由手册进入
/// </summary>
public sealed class MenuModeWindow : UIWindow
{
    #region 冒险与教学

    [SerializeField, Tooltip("首次教学询问和正式模式组")]
    private GameObject prompt, modes;
    [SerializeField, Tooltip("首次选择进入教学或跳过")]
    private Button accept, skip;
    [SerializeField, Tooltip("冒险选择标题")]
    private TMP_Text heading;
    private MainMenuController menuController;
    private bool depart;

    /// <summary>按钮只注册一次，复用时重新读取所属存档</summary>
    protected override void Awake()
    {
        base.Awake();
        accept.onClick.AddListener(() => Choose(true));
        skip.onClick.AddListener(() => Choose(false));
    }

    /// <summary>手动关闭弹窗不算跳过</summary>
    /// <param name="data">当前场景的菜单控制器</param>
    protected override void OnOpening(object data)
    {
        menuController = data as MainMenuController;
        depart = false;
        Display(!GameProgress.Current.Data.answered);
    }

    /// <summary>只显示对应的内容，正式玩法开放前保持禁用</summary>
    /// <param name="ask">是否显示提问</param>
    private void Display(bool ask)
    {
        heading.text = GameWords.Get(ask ? "tutorial" : "modes");
        prompt.SetActive(ask);
        modes.SetActive(!ask);
    }

    /// <summary>保存选择成功后才进入下一步</summary>
    /// <param name="play">进入教学或跳过</param>
    private void Choose(bool play)
    {
        if (!menuController || State != UIWindowState.Open || !prompt.activeSelf) return;
        AudioManager.Instance.PlaySound("button_click");
        if (!GameProgress.Current.MarkTutorial(false, false))
        {
            UIMessageService.ShowToast(GameWords.Get("saveError"));
            return;
        }
        if (!play) { Display(false); return; }
        depart = true;
        CloseSelf();
    }

    /// <summary>收起弹窗后执行一次出发动作</summary>
    protected override void OnClosed()
    {
        if (depart && menuController) menuController.ReplayTutorial();
        menuController = null;
        depart = false;
    }

    #endregion
}
