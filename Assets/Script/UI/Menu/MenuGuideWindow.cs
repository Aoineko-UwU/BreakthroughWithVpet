using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 菜单教程窗口类
/// - 在同一窗口内切换教程页并重置滚动位置，避免教程翻页改变窗口栈。
/// </summary>
public sealed class MenuGuideWindow : UIWindow
{
    #region 界面引用

    [Tooltip("按阅读顺序排列的教程滚动页。")]
    [SerializeField] private ScrollRect[] pages;

    [Tooltip("显示当前页数的文字。")]
    [SerializeField] private TMP_Text pageText;

    [Tooltip("返回上一页的按钮。")]
    [SerializeField] private Button previousButton;

    [Tooltip("打开下一页的按钮。")]
    [SerializeField] private Button nextButton;

    /// <summary>当前显示的页面索引。</summary>
    private int pageIndex;
    [SerializeField, Tooltip("仅在标题及营地的冒险手册显示教学入口")]
    private Button replay;
    private MainMenuController menu;
    /// <summary>当前窗口加载的指南目录</summary>
    private GuideCatalogData catalog;
    /// <summary>当前页标题标签</summary>
    private TMP_Text pageTitle;

    /// <summary>窗口创建时把原图片页替换成可扩展的列表页。</summary>
    protected override void Awake()
    {
        base.Awake();
        replay.onClick.AddListener(Replay);
        catalog = GuideContentBuilder.LoadCatalog();
        pageTitle = transform.Find("SafeArea/Content/Text-Title").GetComponent<TMP_Text>();
        if (pages == null || catalog.pages == null)
            return;

        int count = Mathf.Min(pages.Length, catalog.pages.Length);
        for (int i = 0; i < count; i++)
            GuideContentBuilder.BuildMenuPage(pages[i], catalog.pages[i]);
    }

    #endregion

    #region 页面切换

    /// <summary>每次打开教程都从第一页开始。</summary>
    /// <param name="data">菜单传入控制器，局内保留原有关闭回调。</param>
    protected override void OnOpening(object data)
    {
        menu = data as MainMenuController;
        replay.gameObject.SetActive(menu != null);
        closed = data as System.Action;
        ShowPage(0);
    }

    /// <summary>先收起手册，避免教程与关闭动画重叠</summary>
    private void Replay()
    {
        if (!menu || State != UIWindowState.Open) return;
        AudioManager.Instance.PlaySound("button_click");
        closed = menu.ReplayTutorial;
        CloseSelf();
    }

    /// <summary>显示上一页，保留窗口在原有栈位置。</summary>
    public void PreviousPage()
    {
        if (pageIndex > 0)
            ShowPage(pageIndex - 1);
    }

    /// <summary>显示下一页，保留窗口在原有栈位置。</summary>
    public void NextPage()
    {
        if (pageIndex + 1 < pages.Length)
            ShowPage(pageIndex + 1);
    }

    /// <summary>切换可见页并将新页面滚动至顶部。</summary>
    /// <param name="index">需要显示的页面索引。</param>
    private void ShowPage(int index)
    {
        if (pages == null || pages.Length == 0)
            return;

        index = Mathf.Clamp(index, 0, pages.Length - 1);
        if (State == UIWindowState.Open && pageIndex != index)
            AudioManager.Instance.PlaySound("ui_page");
        pageIndex = index;
        if (pageTitle != null && catalog?.pages != null && index < catalog.pages.Length)
            pageTitle.text = catalog.pages[index].title;
        for (int i = 0; i < pages.Length; i++)
        {
            pages[i].StopMovement();
            pages[i].gameObject.SetActive(i == index);
            if (i != index && pages[i].verticalScrollbar) pages[i].verticalScrollbar.gameObject.SetActive(false);
        }

        Canvas.ForceUpdateCanvases();
        var current = pages[index];
        current.verticalNormalizedPosition = 1f;
        // 首帧先按实际高度判断，后续内容变化交给 ScrollRect 的自动隐藏。
        if (current.verticalScrollbar)
        {
            var view = current.viewport ? current.viewport : (RectTransform)current.transform;
            current.verticalScrollbar.gameObject.SetActive(current.content.rect.height > view.rect.height + 0.01f);
        }
        previousButton.gameObject.SetActive(index > 0);
        nextButton.gameObject.SetActive(index + 1 < pages.Length);
        pageText.text = $"{index + 1} / {pages.Length}";
    }

    #endregion

    /// <summary>关闭后执行一次的回调</summary>
    private System.Action closed;
    /// <summary>清空并调用本次打开登记的关闭回调</summary>
    protected override void OnClosed()
    {
        var callback = closed;
        closed = null;
        menu = null;
        callback?.Invoke();
    }
}
