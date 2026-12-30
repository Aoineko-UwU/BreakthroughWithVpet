using UnityEngine;
using UnityEngine.UI;

/// <summary>保留旧 Toggle 模板的兼容入口，实际设置窗口使用三档选择器。</summary>
[RequireComponent(typeof(Toggle))]
public class FullscreenToggle : MonoBehaviour
{
    private void Start()
    {
        if (DisplayOptions.Mobile) { gameObject.SetActive(false); return; }
        var toggle = GetComponent<Toggle>();
        toggle.SetIsOnWithoutNotify(DisplayOptions.Window != 1);
        toggle.onValueChanged.AddListener(value => DisplayOptions.Select(2, value ? 2 : 1));
    }
}
