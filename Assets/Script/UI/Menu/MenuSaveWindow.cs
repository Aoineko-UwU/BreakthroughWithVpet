using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 标题存档选择
/// - 只展示三个位置的快照，切换在窗口退场后进行，删除需要单独确认
/// </summary>
public sealed class MenuSaveWindow : UIWindow
{
    #region 存档列表

    [SerializeField, Tooltip("存档列表和删除确认页")]
    private GameObject list, confirm;
    [SerializeField, Tooltip("窗口标题和删除前的存档摘要")]
    private TMP_Text title, detail;
    [SerializeField, Tooltip("从 1 号位开始排列的选择按钮和删除按钮")]
    private Button[] rows, remove;
    [SerializeField, Tooltip("每个位置的进度摘要与当前状态")]
    private TMP_Text[] labels, states;
    [SerializeField, Tooltip("确认删除和取消操作")]
    private Button erase, cancel;
    private readonly ProgressFile[] previews = new ProgressFile[ProgressFile.SlotCount];
    private ProgressFile target, pending;
    private MainMenuController menuController;

    /// <summary>每一行的选择与删除各自独立，避免触屏误删</summary>
    protected override void Awake()
    {
        base.Awake();
        for (int i = 0; i < rows.Length; ++i)
        {
            int index = i;
            rows[i].transform.Find("Name").GetComponent<TMP_Text>().text = string.Format(GameWords.Get("slotName"), i + 1);
            rows[i].onClick.AddListener(() => Select(index));
            remove[i].onClick.AddListener(() => Ask(index));
        }
        erase.onClick.AddListener(Erase);
        cancel.onClick.AddListener(() =>
        {
            if (CancelDelete()) AudioManager.Instance.PlaySound("ui_back");
        });
    }

    /// <summary>显示当前账号的位置</summary>
    /// <param name="data">负责切换主题的菜单控制器</param>
    protected override void OnOpening(object data)
    {
        menuController = data as MainMenuController;
        target = null;
        Refresh();
    }

    /// <summary>将最近关卡与难度写入摘要，空档不显示普通难度</summary>
    /// <param name="file">选取的存档</param>
    /// <returns>可供再次核对的玩家进度</returns>
    private static string Summary(ProgressFile file)
    {
        if (file.ReadOnly) return GameWords.Get("slotError");
        if (!file.Created) return GameWords.Get("blankSlot");
        string stage = string.IsNullOrEmpty(file.Level) ? GameWords.Get("campOnly") :
            string.Format(GameWords.Get("campLevel"), file.Level.Substring(file.Level.LastIndexOf('/') + 1));
        return GameWords.Get(PlayerProgress.DifficultyId(file.Difficulty)) + "　" + stage +
            "　" + string.Format(GameWords.Get("campWallet"), file.Data.coins);
    }

    /// <summary>重新读取各位置，禁用损坏或版本超前的记录</summary>
    private void Refresh()
    {
        pending = null;
        list.SetActive(true);
        confirm.SetActive(false);
        title.text = GameWords.Get("slotSelect");
        for (int i = 0; i < rows.Length; ++i)
        {
            var file = previews[i] = GameProgress.Preview(i + 1);
            bool selected = GameProgress.Current.Slot == file.Slot;
            rows[i].interactable = !file.ReadOnly;
            remove[i].gameObject.SetActive(file.Created);
            labels[i].text = Summary(file);
            states[i].text = file.ReadOnly ? "" : GameWords.Get(selected ? "activeSlot" : "slotSwitch");
            states[i].color = selected ? CampColors.Rose : CampColors.Cream;
        }
    }

    /// <summary>关闭确认页，保留列表</summary>
    /// <returns>返回键是否已处理</returns>
    public bool CancelDelete()
    {
        if (pending == null) return false;
        Refresh();
        return true;
    }

    /// <summary>暂存目标位置，退场后再执行</summary>
    /// <param name="index">行号</param>
    private void Select(int index)
    {
        if (State != UIWindowState.Open || pending != null || previews[index].ReadOnly) return;
        AudioManager.Instance.PlaySound("button_click");
        target = previews[index];
        CloseSelf();
    }

    /// <summary>列出将要删除的存档编号与进度</summary>
    /// <param name="index">行号</param>
    private void Ask(int index)
    {
        if (State != UIWindowState.Open || !previews[index].Created) return;
        AudioManager.Instance.PlaySound("button_click");
        pending = previews[index];
        title.text = string.Format(GameWords.Get("slotConfirm"), pending.Slot);
        detail.text = Summary(pending);
        list.SetActive(false);
        confirm.SetActive(true);
    }

    /// <summary>删除成功后才清空界面；当前位被删时同步恢复初始主题</summary>
    private void Erase()
    {
        if (State != UIWindowState.Open || pending == null) return;
        AudioManager.Instance.PlaySound("button_click");
        if (!pending.Delete())
        {
            UIMessageService.ShowToast(GameWords.Get("saveError"));
            Refresh();
            return;
        }
        if (pending.Slot == GameProgress.Current.Slot)
        {
            target = pending;
            GameProgress.SelectSlot(target);
            CloseSelf();
        }
        else Refresh();
    }

    /// <summary>关闭时释放旧快照</summary>
    protected override void OnClosed()
    {
        if (menuController && target != null) menuController.SwitchTo(target);
        menuController = null;
        target = pending = null;
        System.Array.Clear(previews, 0, previews.Length);
    }

    #endregion
}
