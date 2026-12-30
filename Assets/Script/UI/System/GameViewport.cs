using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 游戏视口
/// - 计算固定比例画面和安全范围并同步相机与遮边
/// </summary>
[DefaultExecutionOrder(-10000)]
public sealed class GameViewport : MonoBehaviour
{
    #region 配置与运行状态

    /// <summary>标准画幅的宽高比</summary>
    public const float Aspect = 16f / 9f;
    [Tooltip("左右下上四个遮边矩形")]
    [SerializeField] private RectTransform left, right, bottom, top;
    /// <summary>当前场景使用的主相机</summary>
    private Camera sceneCamera;
    /// <summary>已应用布局的屏幕像素尺寸</summary>
    private Vector2Int size;
    /// <summary>当前画面在屏幕中的像素矩形</summary>
    private Rect frame;

    #endregion

    #region 视口与安全区计算

    /// <summary>求给定屏幕内的居中宽屏画面</summary>
    /// <param name="width">屏幕像素宽度</param>
    /// <param name="height">屏幕像素高度</param>
    /// <returns>剔除黑边的像素矩形</returns>
    public static Rect Fit(int width, int height)
    {
        float w = Mathf.Min(width, height * Aspect);
        float h = Mathf.Min(height, width / Aspect);
        // 投影保持精确的 16:9，栅格边缘落在整像素上。
        int x = Mathf.RoundToInt((width - w) * .5f);
        int y = Mathf.RoundToInt((height - h) * .5f);
        return new Rect(x, y, width - 2 * x, height - 2 * y);
    }

    /// <summary>裁剪安全区到有效画面内</summary>
    /// <param name="width">屏幕像素宽度</param>
    /// <param name="height">屏幕像素高度</param>
    /// <param name="safe">设备安全区的像素矩形</param>
    /// <returns>可布局范围，安全区无效时回退到完整视口</returns>
    public static Rect SafeBounds(int width, int height, Rect safe)
    {
        Rect view = Fit(width, height);
        float x0 = Mathf.Max(view.xMin, safe.xMin);
        float y0 = Mathf.Max(view.yMin, safe.yMin);
        float x1 = Mathf.Min(view.xMax, safe.xMax);
        float y1 = Mathf.Min(view.yMax, safe.yMax);
        // 转屏时系统偶尔会短暂返回上一帧的安全区或空矩形。
        if (x1 <= x0 || y1 <= y0 || safe.xMax > width + 1 || safe.yMax > height + 1) return view;
        return Rect.MinMaxRect(x0, y0, x1, y1);
    }

    /// <summary>检查输入点是否位于游戏画面内</summary>
    /// <param name="pixel">待判断的屏幕坐标</param>
    /// <returns>落在画面范围内时返回真</returns>
    public static bool Contains(Vector2 pixel) => Fit(Screen.width, Screen.height).Contains(pixel);

    #endregion

    #region 跨场景布局

    /// <summary>从资源创建跨场景视口</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        var viewport = Instantiate(Resources.Load<GameViewport>("UI/Viewport"));
        DontDestroyOnLoad(viewport.gameObject);
    }

    /// <summary>订阅场景加载通知</summary>
    private void OnEnable() => SceneManager.sceneLoaded += OnScene;
    /// <summary>解除场景加载订阅</summary>
    private void OnDisable() => SceneManager.sceneLoaded -= OnScene;

    /// <summary>场景切换时重新定位相机</summary>
    /// <param name="scene">刚加载完成的场景</param>
    /// <param name="mode">本次场景加载方式</param>
    private void OnScene(Scene scene, LoadSceneMode mode)
    {
        sceneCamera = Camera.main;
        size = default;
        Update();
    }

    /// <summary>尺寸变化时更新相机视口及四周遮边</summary>
    private void Update()
    {
        int w = Screen.width, h = Screen.height;
        if (w <= 0 || h <= 0) return;
        if (!sceneCamera)
        {
            sceneCamera = Camera.main;
            if (!sceneCamera) return;
            size = default;
        }
        if (size.x == w && size.y == h) return;
        size = new Vector2Int(w, h);
        frame = Fit(w, h);
        float x = frame.xMin / w, y = frame.yMin / h;
        sceneCamera.rect = Rect.MinMaxRect(x, y, 1 - x, 1 - y);
        sceneCamera.aspect = Aspect;
        Place(left, 0, 0, x, 1);
        Place(right, 1 - x, 0, 1, 1);
        Place(bottom, 0, 0, 1, y);
        Place(top, 0, 1 - y, 1, 1);
    }

    /// <summary>将一块遮边定位到归一化锚点区域</summary>
    /// <param name="bar">待布局的遮边矩形</param>
    /// <param name="x0">左侧锚点</param>
    /// <param name="y0">下侧锚点</param>
    /// <param name="x1">右侧锚点</param>
    /// <param name="y1">上侧锚点</param>
    private static void Place(RectTransform bar, float x0, float y0, float x1, float y1)
    {
        bar.gameObject.SetActive(x1 > x0 && y1 > y0);
        bar.anchorMin = new Vector2(x0, y0);
        bar.anchorMax = new Vector2(x1, y1);
        bar.offsetMin = bar.offsetMax = Vector2.zero;
    }

    #endregion
}
