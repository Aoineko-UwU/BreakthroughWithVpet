using UnityEngine;
using UnityEngine.UI;

#region 平台操作提示

/// <summary>
/// 关卡平台操作
/// - 在桌面提示与触屏操作按钮间切换
/// </summary>
[DisallowMultipleComponent]
public sealed class DuskCampSceneUITheme : MonoBehaviour
{
    [Tooltip("只在非触屏布局展示的键盘提示")]
    [SerializeField] private GameObject[] keyboardHints;
    [Tooltip("触屏放置时的旋转与取消按钮")]
    [SerializeField] private Button rotate, cancel;

    /// <summary>按平台显示提示并绑定触屏按钮</summary>
    private void Awake()
    {
        bool touch = DisplayOptions.Mobile;
        foreach (var hint in keyboardHints) hint.SetActive(!touch);
        rotate.gameObject.SetActive(false);
        cancel.gameObject.SetActive(false);
        if (!touch) { enabled = false; return; }
        rotate.onClick.AddListener(() => DragController.Instance.RotateSelection());
        cancel.onClick.AddListener(() => DragController.Instance.CancelSelection());
    }

    /// <summary>根据放置状态和物品类型控制按钮可见性</summary>
    private void LateUpdate()
    {
        var drag = DragController.Instance;
        bool visible = drag && drag.isSelected && Time.timeScale > 0;
        cancel.gameObject.SetActive(visible);
        rotate.gameObject.SetActive(visible && drag.CanRotate);
    }
}

#endregion
