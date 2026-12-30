using UnityEngine;
using UnityEngine.UI;

#region 窗口模式兼容

/// <summary>
/// 旧版全屏开关
/// - 将已有开关的选择映射到统一窗口选项
/// </summary>
[RequireComponent(typeof(Toggle))]
public class FullscreenToggle : MonoBehaviour
{
    /// <summary>绑定开关与窗口化、无边框模式</summary>
    private void Start()
    {
        if (DisplayOptions.Mobile) { gameObject.SetActive(false); return; }
        var toggle = GetComponent<Toggle>();
        toggle.SetIsOnWithoutNotify(DisplayOptions.Window != 1);
        toggle.onValueChanged.AddListener(value => DisplayOptions.Select(2, value ? 2 : 1));
    }
}

#endregion
