using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 全局UI根节点
/// - 创建常驻Canvas与分层容器，统一承载非HUD界面。
/// </summary>
public sealed class UIRoot : MonoBehaviour
{
    #region Canvas与层级

    /// <summary>UI根Canvas的排序层级，确保普通UI位于游戏HUD之上。</summary>
    private const int CanvasSortOrder = 1000;

    /// <summary>承载所有非HUD窗口的全局Canvas。</summary>
    [Tooltip("承载全局UI窗口与过渡层的独立Canvas。")]
    [SerializeField] private Canvas globalCanvas;

    /// <summary>普通页面层。</summary>
    private RectTransform screenLayer;

    /// <summary>模态窗口层。</summary>
    private RectTransform modalLayer;

    /// <summary>浮层层。</summary>
    private RectTransform popupLayer;

    /// <summary>消息层。</summary>
    private RectTransform toastLayer;

    /// <summary>跨场景常驻的全屏过渡层。</summary>
    private UITransition transition;

    #endregion

    #region 初始化

    /// <summary>确保Canvas与所有UI层级已经创建。</summary>
    public void EnsureReady()
    {
        if (globalCanvas == null)
        {
            Transform existing = transform.Find("Canvas_Global");
            if (existing != null)
                globalCanvas = existing.GetComponent<Canvas>();
            if (globalCanvas == null)
            {
                GameObject canvasObject = new GameObject("Canvas_Global", typeof(RectTransform), typeof(Canvas));
                canvasObject.transform.SetParent(transform, false);
                globalCanvas = canvasObject.GetComponent<Canvas>();
            }
        }

        globalCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        globalCanvas.sortingOrder = CanvasSortOrder;

        CanvasScaler scaler = globalCanvas.GetComponent<CanvasScaler>();
        if (scaler == null)
            scaler = globalCanvas.gameObject.AddComponent<CanvasScaler>();

        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        if (globalCanvas.GetComponent<GraphicRaycaster>() == null)
            globalCanvas.gameObject.AddComponent<GraphicRaycaster>();

        screenLayer = EnsureLayer(screenLayer, "Screen", 0);
        modalLayer = EnsureLayer(modalLayer, "Modal", 10);
        popupLayer = EnsureLayer(popupLayer, "Popup", 20);
        toastLayer = EnsureLayer(toastLayer, "Toast", 30);
        transition = EnsureTransition(transition);
    }

    /// <summary>
    /// 创建常驻UI根节点。
    /// </summary>
    /// <param name="parent">可选的父节点；全局UI根通常不设置父节点。</param>
    /// <returns>已经完成基础初始化的UI根节点。</returns>
    public static UIRoot Create(Transform parent = null)
    {
        GameObject rootObject = new GameObject(nameof(UIRoot));
        rootObject.transform.SetParent(parent, false);
        UIRoot root = rootObject.AddComponent<UIRoot>();
        root.EnsureReady();
        return root;
    }

    /// <summary>根据层级返回对应的界面挂载节点。</summary>
    /// <param name="layer">目标UI层级。</param>
    /// <returns>目标层级的Transform。</returns>
    public Transform GetLayer(UILayer layer)
    {
        EnsureReady();
        switch (layer)
        {
            case UILayer.Screen:
                return screenLayer;
            case UILayer.Modal:
                return modalLayer;
            case UILayer.Popup:
                return popupLayer;
            case UILayer.Toast:
                return toastLayer;
            default:
                return modalLayer;
        }
    }

    /// <summary>获取跨场景常驻的全屏过渡层。</summary>
    public UITransition Transition
    {
        get
        {
            EnsureReady();
            return transition;
        }
    }

    /// <summary>创建或复用指定排序值的UI层节点。</summary>
    /// <param name="current">当前缓存的层节点。</param>
    /// <param name="layerName">层节点名称。</param>
    /// <param name="siblingIndex">层节点顺序。</param>
    /// <returns>可用的层节点。</returns>
    private RectTransform EnsureLayer(RectTransform current, string layerName, int siblingIndex)
    {
        if (current == null)
        {
            Transform child = globalCanvas.transform.Find(layerName);
            current = child as RectTransform;
            if (current == null)
            {
                GameObject layerObject = new GameObject(layerName, typeof(RectTransform));
                current = layerObject.GetComponent<RectTransform>();
                current.SetParent(globalCanvas.transform, false);
            }
        }

        if (current.parent != globalCanvas.transform)
            current.SetParent(globalCanvas.transform, false);

        current.SetSiblingIndex(siblingIndex);
        if (layerName == "Toast")
        {
            if (!current.GetComponent<UISafeArea>()) current.gameObject.AddComponent<UISafeArea>();
            return current;
        }
        current.anchorMin = Vector2.zero;
        current.anchorMax = Vector2.one;
        current.offsetMin = Vector2.zero;
        current.offsetMax = Vector2.zero;
        return current;
    }

    /// <summary>创建或复用全局过渡层，并将其置于所有UI层级之上。</summary>
    /// <param name="current">当前缓存的过渡层。</param>
    /// <returns>可用的过渡层组件。</returns>
    private UITransition EnsureTransition(UITransition current)
    {
        bool isNew = false;
        if (current == null)
        {
            Transform child = globalCanvas.transform.Find("Transition");
            current = child != null ? child.GetComponent<UITransition>() : null;
            if (current == null)
            {
                GameObject transitionObject = new GameObject("Transition", typeof(RectTransform), typeof(Image), typeof(UITransition));
                transitionObject.transform.SetParent(globalCanvas.transform, false);
                current = transitionObject.GetComponent<UITransition>();
                isNew = true;
            }
        }

        if (current.transform.parent != globalCanvas.transform)
            current.transform.SetParent(globalCanvas.transform, false);

        RectTransform rectTransform = current.transform as RectTransform;
        rectTransform.SetSiblingIndex(4);
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;

        Image image = current.GetComponent<Image>();
        image.raycastTarget = true;
        if (isNew)
            current.Initialize(image, Color.white, 1f);
        return current;
    }

    #endregion
}
