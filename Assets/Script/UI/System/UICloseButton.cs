using UnityEngine;

#region 关闭事件

/// <summary>
/// UI关闭按钮
/// - 优先通过UIManager关闭所属窗口；未纳入管理器的过渡期场景实例则直接隐藏所属窗口。
/// </summary>
public sealed class UICloseButton : MonoBehaviour
{
    /// <summary>
    /// 关闭按钮所属的最近UIWindow。
    /// </summary>
    public void Close()
    {
        UIWindow window = GetComponentInParent<UIWindow>(true);
        if (window == null)
        {
            Debug.LogError($"UI关闭按钮没有找到所属UIWindow：{name}", this);
            return;
        }

        if (window.State == UIWindowState.Open && AudioManager.Instance)
            AudioManager.Instance.PlaySound("ui_back");
        if (UIManager.CloseUI(window))
            return;

        // 兼容尚未完全迁移、仍由场景脚本控制显示状态的旧实例。
        window.gameObject.SetActive(false);
    }
}

#endregion
