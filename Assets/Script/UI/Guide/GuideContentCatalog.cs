using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

#region 指南数据与列表构建

/// <summary>
/// 指南目录
/// - 从教程 JSON 读取分页数据
/// </summary>
[Serializable]
public sealed class GuideCatalogData
{
    /// <summary>按展示顺序排列的页面</summary>
    public GuidePageData[] pages;
}

/// <summary>
/// 指南页面
/// - 描述单页标题、导语和列表内容
/// </summary>
[Serializable]
public sealed class GuidePageData
{
    /// <summary>页面标题</summary>
    public string title;
    /// <summary>列表上方的简短引导</summary>
    public string intro;
    /// <summary>当前页的条目</summary>
    public GuideEntryData[] entries;
}

/// <summary>
/// 指南条目
/// - 保存图标、分平台说明和属性列表
/// </summary>
[Serializable]
public sealed class GuideEntryData
{
    /// <summary>图标资源名</summary>
    public string icon;
    /// <summary>条目标题</summary>
    public string title;
    /// <summary>默认简述</summary>
    public string summary;
    /// <summary>默认正文、触屏简述与触屏正文</summary>
    public string body, mobileSummary, mobileBody;
    /// <summary>需要列出的属性</summary>
    public GuideStatData[] stats;
}

/// <summary>
/// 指南属性
/// - 记录用于展示的一项数值或风险
/// </summary>
[Serializable]
public sealed class GuideStatData
{
    /// <summary>属性名称</summary>
    public string label;
    /// <summary>展示值</summary>
    public string value;
    /// <summary>是否突出显示风险</summary>
    public bool risk;
}

/// <summary>
/// 指南列表构建器
/// - 按目录数据在滚动容器中布置行预制体
/// </summary>
public static class GuideContentBuilder
{
    /// <summary>反序列化资源目录中的教程数据</summary>
    /// <returns>完整的分页目录</returns>
    public static GuideCatalogData LoadCatalog() =>
        JsonUtility.FromJson<GuideCatalogData>(Resources.Load<TextAsset>("UI/Guide/catalog").text);

    // 编辑器与运行时共用行预制体，复用已经排好的行，JSON 新增条目时才扩容。
    /// <summary>在指定滚动区域构建一页指南</summary>
    /// <param name="scroll">承载条目的滚动视图</param>
    /// <param name="page">本页配置</param>
    public static void BuildMenuPage(ScrollRect scroll, GuidePageData page)
    {
        var content = scroll.content;
        var intro = content.Find("Intro").GetComponent<TMP_Text>();
        intro.text = page.intro;
        int count = page.entries.Length;
        var rows = content.GetComponentsInChildren<GuideRow>(true);
        for (int i = 0; i < Mathf.Max(rows.Length, count); ++i)
        {
            GuideRow row = i < rows.Length ? rows[i] :
                UnityEngine.Object.Instantiate(Resources.Load<GuideRow>("UI/GuideRow"), content);
            row.gameObject.SetActive(i < count);
            if (i < count) row.Bind(page.entries[i]);
        }
    }
}

#endregion
