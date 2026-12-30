using UnityEngine;
using UnityEngine.UI;

/// <summary>关卡画布的平台交互。外观和安全区在 GameHUD 中维护。</summary>
[DisallowMultipleComponent]
public sealed class DuskCampSceneUITheme : MonoBehaviour
{
    [SerializeField] private GameObject[] keyboardHints;
    [SerializeField] private Button rotate, cancel;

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

    private void LateUpdate()
    {
        var drag = DragController.Instance;
        bool visible = drag && drag.isSelected && Time.timeScale > 0;
        cancel.gameObject.SetActive(visible);
        rotate.gameObject.SetActive(visible && drag.CanRotate);
    }
}
