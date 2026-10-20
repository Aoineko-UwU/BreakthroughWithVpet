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

    #endregion

    #region 页面切换

    /// <summary>每次打开教程都从第一页开始。</summary>
    /// <param name="data">当前窗口不使用额外打开参数。</param>
    protected override void OnOpening(object data)
    {
        ShowPage(0);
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
        pageIndex = index;
        for (int i = 0; i < pages.Length; i++)
        {
            pages[i].StopMovement();
            pages[i].gameObject.SetActive(i == index);
        }

        Canvas.ForceUpdateCanvases();
        pages[index].verticalNormalizedPosition = 1f;
        previousButton.gameObject.SetActive(index > 0);
        nextButton.gameObject.SetActive(index + 1 < pages.Length);
        pageText.text = $"{index + 1} / {pages.Length}";
    }

    #endregion
}
