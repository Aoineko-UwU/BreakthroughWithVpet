using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

#region 列表行显示

/// <summary>
/// 指南列表行
/// - 按当前平台展示图标、说明和属性
/// </summary>
public sealed class GuideRow : MonoBehaviour
{
    [Tooltip("条目图标容器")]
    [SerializeField] private Image icon;
    [Tooltip("依次绑定标题、简述、正文和属性文本")]
    [SerializeField] private TMP_Text heading, summary, body, stats;
    /// <summary>读取条目并优先选用当前平台对应的说明</summary>
    /// <param name="entry">待显示的指南数据</param>
    public void Bind(GuideEntryData entry)
    {
        icon.sprite = Resources.Load<Sprite>("UI/Guide/" + entry.icon);
        heading.text = entry.title;
        bool mobile = DisplayOptions.Mobile;
        summary.text = mobile && !string.IsNullOrEmpty(entry.mobileSummary) ? entry.mobileSummary : entry.summary;
        // 只有额外的操作或限制才占第二行，复用行时同时恢复可见性。
        body.text = (mobile && !string.IsNullOrEmpty(entry.mobileBody) ? entry.mobileBody : entry.body) ?? string.Empty;
        body.gameObject.SetActive(!string.IsNullOrWhiteSpace(body.text));
        var details = new StringBuilder();
        if (entry.stats != null)
        {
            foreach (var stat in entry.stats)
            {
                if (details.Length > 0) details.AppendLine();
                details.Append(stat.risk ? "<color=#FF9DA9>" : "<color=#FFDB9E>")
                    .Append(stat.label).Append("   ").Append(stat.value).Append("</color>");
            }
        }
        stats.text = details.ToString();
        stats.gameObject.SetActive(details.Length > 0);
    }
}

#endregion
