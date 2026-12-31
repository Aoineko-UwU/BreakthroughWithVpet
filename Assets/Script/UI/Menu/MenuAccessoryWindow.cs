using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 营地饰品仓库
/// - 查看收藏、选定佩戴位置，满位替换前允许取消。每次打开重新读取当前档
/// </summary>
public sealed class MenuAccessoryWindow : UIWindow
{
    #region 视图与选择

    [SerializeField, Tooltip("装备与收藏的格子容器")] private RectTransform slots, collection;
    [SerializeField, Tooltip("装备标题、装备和收藏数量")] private TMP_Text heading, wornCount, ownedCount;
    [SerializeField, Tooltip("详情图标与文字")] private Image portrait;
    [SerializeField, Tooltip("选中饰品的名称、效果或未获得线索")] private TMP_Text itemName, description;
    [SerializeField, Tooltip("装备、替换、卸下或取消")] private Button action;
    [SerializeField, Tooltip("装备区与收藏区的横向滚动")] private ScrollRect slotScroll, itemScroll;
    private TMP_Text actionText;
    private ProgressFile file;
    private PlayerProgress data;
    private string revision;
    private AccessoryCatalog catalog;
    private MainMenuView menu;
    private string selected;
    private bool replacing;
    private readonly List<Cell> top = new(), bottom = new();
    private static readonly Color Gold = new Color32(255, 213, 151, 255);
    private static readonly Color Shade = new Color32(39, 33, 56, 255);

    /// <summary>
    /// 可复用的饰品格
    /// - 装备格和收藏格共用图标与名称，收藏格额外显示佩戴位置
    /// </summary>
    private sealed class Cell
    {
        public Button button;
        public Image icon;
        public TMP_Text name, badge;
        public GameObject mark;
    }

    /// <summary>只在首次加载时登记操作</summary>
    protected override void Awake()
    {
        base.Awake();
        actionText = action.GetComponentInChildren<TMP_Text>(true);
        action.onClick.AddListener(Use);
    }

    /// <summary>根据存档容量与目录数量复用、补充格子</summary>
    /// <param name="root">当前行</param>
    /// <param name="cells">绑定缓存</param>
    /// <param name="count">显示数量</param>
    /// <param name="equipped">是否代表身上装备</param>
    private void EnsureCells(RectTransform root, List<Cell> cells, int count, bool equipped)
    {
        while (cells.Count < count)
        {
            int i = cells.Count;
            var tr = i < root.childCount ? root.GetChild(i) : Instantiate(root.GetChild(0), root);
            var cell = new Cell
            {
                button = tr.GetComponent<Button>(),
                name = tr.Find("Name").GetComponent<TMP_Text>(),
                icon = tr.Find("Icon").GetComponent<Image>(),
                mark = tr.Find("Mark").gameObject
            };
            if (!equipped) cell.badge = tr.Find("Badge").GetComponent<TMP_Text>();
            cell.button.onClick.AddListener(() => Select(equipped, i));
            cells.Add(cell);
        }
        for (int i = 0; i < root.childCount; ++i) root.GetChild(i).gameObject.SetActive(i < count);
    }

    /// <summary>绑定当前档。空位只显示加号，目录可横向扩展</summary>
    /// <param name="context">本次打开的主菜单</param>
    protected override void OnOpening(object context)
    {
        file = GameProgress.Current;
        menu = context as MainMenuView;
        catalog = AccessoryCatalog.Current;
        data = file.Data;
        revision = file.RevisionId;
        replacing = false;
        var first = Array.Find(catalog.items, e => data.owned.Contains(e.id));
        selected = first?.id ?? catalog.items[0].id;
        EnsureCells(slots, top, data.equipped.Count, true);
        EnsureCells(collection, bottom, catalog.items.Length, false);
        Refresh();
        ResetRow(slotScroll);
        ResetRow(itemScroll);
    }

    /// <summary>只有存在溢出时才允许横向滑动</summary>
    /// <param name="row">容纳装备或收藏的滚动区</param>
    private static void ResetRow(ScrollRect row)
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(row.content);
        row.StopMovement();
        row.horizontalNormalizedPosition = 0;
        row.horizontal = row.content.rect.width > row.viewport.rect.width + .5f;
    }

    /// <summary>移除对上一档和上一场景的引用</summary>
    protected override void OnClosed()
    {
        portrait.rectTransform.DOKill();
        menu = null;
        file = null;
        data = null;
        revision = selected = null;
        replacing = false;
    }
    #endregion

    #region 换装

    /// <summary>取消满位替换不影响当前装备</summary>
    /// <returns>是否仅需关闭选位状态</returns>
    public bool CancelSwap()
    {
        if (!replacing) return false;
        replacing = false;
        Refresh();
        return true;
    }

    /// <summary>选择物品或明确指定替换位置</summary>
    /// <param name="equipped">是否点击装备区</param>
    /// <param name="index">对应行的索引</param>
    private void Select(bool equipped, int index)
    {
        if (State != UIWindowState.Open) return;
        if (equipped && (replacing || data.equipped[index] == ""))
        {
            Save(index, selected);
            return;
        }
        replacing = false;
        AudioManager.Instance.PlaySound("button_click");
        selected = equipped ? data.equipped[index] : catalog.items[index].id;
        Refresh();
        portrait.rectTransform.DOKill();
        portrait.rectTransform.localScale = Vector3.one * .88f;
        portrait.rectTransform.DOScale(1, .16f).SetUpdate(true).SetEase(Ease.OutCubic);
    }

    /// <summary>有空位直接装入，满位先选换下哪件</summary>
    private void Use()
    {
        if (State != UIWindowState.Open || CancelSwap()) return;
        int worn = data.equipped.IndexOf(selected);
        int empty = data.equipped.IndexOf("");
        if (worn >= 0) Save(worn, "");
        else if (empty >= 0) Save(empty, selected);
        else
        {
            replacing = true;
            Refresh();
        }
    }

    /// <summary>按玩家确认的档案修订保存，失败不提前更新图标</summary>
    /// <param name="index">变更的佩戴位置</param>
    /// <param name="id">要装备的编号，空表示卸下</param>
    private void Save(int index, string id)
    {
        if (file != GameProgress.Current || !file.ChangeAccessory(revision, index, id))
        {
            UIMessageService.ShowToast(GameWords.Get("saveError"));
            return;
        }
        AudioManager.Instance.PlaySound("button_click");
        revision = file.RevisionId;
        data = file.Data;
        replacing = false;
        if (catalog.Find(selected) == null) selected = catalog.items[0].id;
        Refresh();
        if (menu) menu.RefreshProfile();
    }
    #endregion

    #region 装备、收藏和详情

    /// <summary>未解锁项目不泄露名称和数值，旧版本未知的已装备编号允许卸下</summary>
    private void Refresh()
    {
        int current = data.equipped.IndexOf(selected);
        bool acquired = data.owned.Contains(selected);
        int free = data.equipped.FindAll(string.IsNullOrEmpty).Count;
        heading.text = GameWords.Get(replacing ? "gearPickSlot" : "gearWorn");
        heading.color = replacing ? Gold : CampColors.Cream;
        wornCount.text = $"{data.equipped.Count - free} / {data.equipped.Count}";
        for (int i = 0; i < data.equipped.Count; i++)
        {
            var cell = top[i];
            string id = data.equipped[i];
            var definition = catalog.Find(id);
            cell.button.interactable = id != "" || acquired && current < 0;
            cell.icon.enabled = definition != null;
            cell.icon.sprite = definition?.icon;
            cell.name.text = id == "" ? "+" : definition == null ? "?" : GameWords.Get(definition.title);
            cell.name.rectTransform.anchoredPosition = new Vector2(definition == null ? 0 : 32, 0);
            cell.button.image.color = id == "" ? Shade : CampColors.Raised;
            cell.mark.SetActive(replacing);
        }
        int unlocked = 0;
        for (int i = 0; i < catalog.items.Length; i++)
        {
            var entry = catalog.items[i];
            var cell = bottom[i];
            bool owned = data.owned.Contains(entry.id);
            if (owned) ++unlocked;
            bool active = selected == entry.id;
            cell.button.image.color = active || !owned ? CampColors.Raised : Shade;
            cell.mark.SetActive(active);
            cell.name.text = owned ? GameWords.Get(entry.title) : "???";
            cell.icon.sprite = entry.icon;
            cell.icon.color = owned ? Color.white : Color.black;
            int position = data.equipped.IndexOf(entry.id);
            cell.badge.gameObject.SetActive(position >= 0);
            cell.badge.text = (position + 1).ToString();
        }
        ownedCount.text = $"{unlocked} / {catalog.items.Length}";
        var item = catalog.Find(selected);
        portrait.enabled = item != null;
        portrait.sprite = item?.icon;
        portrait.color = acquired ? Color.white : Color.black;
        portrait.GetComponent<Outline>().enabled = !acquired;
        itemName.text = item == null ? "?" : GameWords.Get(acquired ? item.title : "gearHidden");
        description.text = item == null ? "" : acquired ? catalog.Describe(item) : GameWords.Get(item.clue);
        action.gameObject.SetActive(acquired);
        bool secondary = replacing || current >= 0;
        action.image.color = secondary ? CampColors.Raised : CampColors.Rose;
        actionText.color = secondary ? CampColors.Cream : CampColors.Ink;
        actionText.text = GameWords.Get(replacing ? "campCancel" :
            current >= 0 ? "gearOff" : free > 0 ? "gearOn" : "gearReplace");
    }

    #endregion
}
