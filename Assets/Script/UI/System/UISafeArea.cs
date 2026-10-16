using UnityEngine;

/// <summary>
/// UI安全区适配组件
/// - 根据设备安全区实时调整RectTransform锚点，避免刘海、圆角和系统手势区域遮挡内容。
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public sealed class UISafeArea : MonoBehaviour
{
    #region 运行时状态

    /// <summary>需要适配的根RectTransform。</summary>
    private RectTransform targetRectTransform;

    /// <summary>上一次应用的屏幕尺寸。</summary>
    private Vector2Int lastScreenSize;

    /// <summary>上一次应用的安全区像素矩形。</summary>
    private Rect lastSafeArea;

    #endregion

    #region 生命周期

    /// <summary>初始化安全区适配目标并立即应用当前设备安全区。</summary>
    private void OnEnable()
    {
        targetRectTransform = GetComponent<RectTransform>();
        ApplySafeArea(true);
    }

    /// <summary>在分辨率、旋转或系统安全区变化时重新计算锚点。</summary>
    private void Update()
    {
        ApplySafeArea(false);
    }

    #endregion

    #region 安全区计算

    /// <summary>
    /// 将屏幕像素安全区转换为相对锚点并应用到目标RectTransform。
    /// </summary>
    /// <param name="forceApply">是否忽略缓存状态强制刷新。</param>
    private void ApplySafeArea(bool forceApply)
    {
        if (targetRectTransform == null)
            targetRectTransform = GetComponent<RectTransform>();

        if (Screen.width <= 0 || Screen.height <= 0)
            return;

        Rect safeArea = Screen.safeArea;
        Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
        if (!forceApply && screenSize == lastScreenSize && safeArea == lastSafeArea)
            return;

        Vector2 screenSizeVector = new Vector2(Screen.width, Screen.height);
        Vector2 anchorMin = safeArea.position / screenSizeVector;
        Vector2 anchorMax = (safeArea.position + safeArea.size) / screenSizeVector;

        targetRectTransform.anchorMin = anchorMin;
        targetRectTransform.anchorMax = anchorMax;
        targetRectTransform.offsetMin = Vector2.zero;
        targetRectTransform.offsetMax = Vector2.zero;

        lastScreenSize = screenSize;
        lastSafeArea = safeArea;
    }

    #endregion
}
