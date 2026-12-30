using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class GuideRow : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text heading, summary, body, stats;
    public void Bind(GuideEntryData entry)
    {
        icon.sprite = Resources.Load<Sprite>("UI/Guide/" + entry.icon);
        heading.text = entry.title;
        bool mobile = DisplayOptions.Mobile;
        summary.text = mobile && !string.IsNullOrEmpty(entry.mobileSummary) ? entry.mobileSummary : entry.summary;
        body.text = mobile && !string.IsNullOrEmpty(entry.mobileBody) ? entry.mobileBody : entry.body;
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
