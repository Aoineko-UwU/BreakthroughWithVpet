using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 菜单难度窗口类
/// - 显示难度说明并确认选择，通过打开参数通知主菜单进入游戏。
/// </summary>
public sealed class MenuDifficultyWindow : UIWindow
{
    #region 界面引用

    [Tooltip("按简单、普通、困难顺序排列的选择按钮。")]
    [SerializeField] private Button[] difficultyButtons;

    [Tooltip("当前选择的难度名称和说明。")]
    [SerializeField] private TMP_Text description;

    [Tooltip("确认当前难度并进入游戏的按钮。")]
    [SerializeField] private Button confirmButton;

    /// <summary>
    /// 建档请求
    /// - 保留原位置并在写盘成功后进入营地
    /// </summary>
    public sealed class Request
    {
        /// <summary>打开时选中的存档位</summary>
        public ProgressFile file;
        /// <summary>窗口收起后的入营操作</summary>
        public Action enter;
    }

    private Request request;
    [SerializeField, Tooltip("随选中难度显示本次未结算金币的损失规则")]
    private TMP_Text loss;

    /// <summary>当前选中的难度。</summary>
    private GameDifficultyLevel selectedDifficulty;

    /// <summary>是否已经确认，防止重复提交。</summary>
    private bool confirmed;

    #endregion

    #region 窗口生命周期

    /// <summary>刷新难度并接收开始游戏回调。</summary>
    /// <param name="data">由主菜单传入的难度确认回调。</param>
    protected override void OnOpening(object data)
    {
        request = data as Request;
        confirmed = false;
        confirmButton.interactable = request?.file != null;
        SetSelection(GameDifficultyLevel.Normal);
    }

    /// <summary>等待窗口退场结束后通知流程控制器，并释放场景回调。</summary>
    protected override void OnClosed()
    {
        Action callback = confirmed && request.file == GameProgress.Current ? request.enter : null;
        request = null;
        confirmed = false;
        callback?.Invoke();
    }

    #endregion

    #region 难度选择

    /// <summary>选择简单难度并展示说明，兼容鼠标与触屏点击。</summary>
    public void SelectEasy() => SetSelection(GameDifficultyLevel.Easy);

    /// <summary>选择普通难度并展示说明。</summary>
    public void SelectNormal() => SetSelection(GameDifficultyLevel.Normal);

    /// <summary>选择困难难度并展示说明。</summary>
    public void SelectHard() => SetSelection(GameDifficultyLevel.Hard);

    /// <summary>确认当前难度并开始关闭窗口。</summary>
    public void Confirm()
    {
        if (State != UIWindowState.Open || confirmed || request == null)
            return;
        if (request.file != GameProgress.Current || !request.file.Create(selectedDifficulty))
        {
            UIMessageService.ShowToast(GameWords.Get("saveError"));
            return;
        }

        confirmed = true;
        confirmButton.interactable = false;
        AudioManager.Instance.PlaySound("button_click");
        CloseSelf();
    }

    /// <summary>更新说明和选择标记，不依赖指针悬停展示关键信息。</summary>
    /// <param name="difficulty">需要显示的难度。</param>
    private void SetSelection(GameDifficultyLevel difficulty)
    {
        selectedDifficulty = difficulty;
        string[] names = { "easy", "normal", "hard" };
        for (int index = 0; index < difficultyButtons.Length; index++)
        {
            TMP_Text label = difficultyButtons[index].GetComponentInChildren<TMP_Text>(true);
            label.text = GameWords.Get(names[index]);
            bool selected = index == (int)difficulty;
            difficultyButtons[index].image.color = selected ? CampColors.Rose : CampColors.Raised;
            label.color = selected ? CampColors.Ink : CampColors.Cream;
        }

        description.text = GetDescription(difficulty);
        loss.text = GameWords.Get(difficulty == GameDifficultyLevel.Easy ? "campEasy" :
            difficulty == GameDifficultyLevel.Hard ? "campHard" : "campNormal");
    }

    /// <summary>读取待选难度的数值，预览时不改动当前档位</summary>
    /// <param name="difficulty">玩家准备选用的难度</param>
    /// <returns>生命、攻击、补给和倍率对照</returns>
    public static string GetDescription(GameDifficultyLevel difficulty) =>
        FormatStats(GameDifficultySystem.Instance.ConfigFor(difficulty));

    /// <summary>编辑器和游戏使用同一份格式及数据</summary>
    /// <param name="config">选中档位的配置</param>
    /// <returns>按游戏词典排列的数值</returns>
    public static string FormatStats(GameDifficultyConfig config) =>
        string.Format(System.Globalization.CultureInfo.InvariantCulture, GameWords.Get("difficultyStats"),
            config.vpetMaxHealth, config.vpetAttackDamage, config.itemAddCooldown,
            config.vpetRecoverMultiplier, config.enemyHealthMultiplier);

    #endregion
}
