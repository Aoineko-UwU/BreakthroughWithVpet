using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 教程目录的可序列化数据结构。正文放在 Resources/UI/Guide/catalog.json，
/// 道具图标使用 Resources/UI/Guide 下的现有像素图标。
/// </summary>
[Serializable]
public sealed class GuideCatalogData
{
    public GuidePageData[] pages;
}

[Serializable]
public sealed class GuidePageData
{
    public string title;
    public string intro;
    public GuideEntryData[] entries;
}

[Serializable]
public sealed class GuideEntryData
{
    public string icon;
    public string title;
    public string summary;
    public string body, mobileSummary, mobileBody;
    public GuideStatData[] stats;
}

[Serializable]
public sealed class GuideStatData
{
    public string label;
    public string value;
    public bool risk;
}

/// <summary>
/// 从教程目录创建运行时列表。窗口和局内教程共用这里的排版规则。
/// </summary>
public static class GuideContentBuilder
{
    public static GuideCatalogData LoadCatalog() =>
        JsonUtility.FromJson<GuideCatalogData>(Resources.Load<TextAsset>("UI/Guide/catalog").text);

    // 编辑器与运行时共用行预制体，复用已经排好的行，JSON 新增条目时才扩容。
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
