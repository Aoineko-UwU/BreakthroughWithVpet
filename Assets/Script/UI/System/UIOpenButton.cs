using UnityEngine;

/// <summary>
/// UI打开按钮
/// - 将按钮点击转换为UIManager的统一打开调用，避免按钮直接依赖场景层级。
/// </summary>
public sealed class UIOpenButton : MonoBehaviour
{
    #region Inspector配置

    /// <summary>需要打开的UI注册Key。</summary>
    [Tooltip("点击按钮后交给UIManager打开的UI注册Key。")]
    [SerializeField] private string uiKey;

    #endregion

    #region 统一调用

    /// <summary>通过UIManager打开配置的UI。</summary>
    public void Open()
    {
        if (string.IsNullOrWhiteSpace(uiKey))
        {
            Debug.LogError($"UI打开按钮缺少UI Key：{name}", this);
            return;
        }

        UIManager.OpenUI(uiKey);
    }

    #endregion
}
