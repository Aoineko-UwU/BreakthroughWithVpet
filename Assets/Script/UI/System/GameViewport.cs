using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>单一的横屏画面定义。世界相机、黑边、屏幕 UI 和输入共享同一组像素边界。</summary>
[DefaultExecutionOrder(-10000)]
public sealed class GameViewport : MonoBehaviour
{
    public const float Aspect = 16f / 9f;
    [SerializeField] private RectTransform left, right, bottom, top;
    private Camera sceneCamera;
    private Vector2Int size;
    private Rect frame;

    public static Rect Fit(int width, int height)
    {
        float w = Mathf.Min(width, height * Aspect);
        float h = Mathf.Min(height, width / Aspect);
        // 投影保持精确的 16:9，栅格边缘落在整像素上。
        int x = Mathf.RoundToInt((width - w) * .5f);
        int y = Mathf.RoundToInt((height - h) * .5f);
        return new Rect(x, y, width - 2 * x, height - 2 * y);
    }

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

    public static bool Contains(Vector2 pixel) => Fit(Screen.width, Screen.height).Contains(pixel);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        var viewport = Instantiate(Resources.Load<GameViewport>("UI/Viewport"));
        DontDestroyOnLoad(viewport.gameObject);
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnScene;
    private void OnDisable() => SceneManager.sceneLoaded -= OnScene;

    private void OnScene(Scene scene, LoadSceneMode mode)
    {
        sceneCamera = Camera.main;
        size = default;
        Update();
    }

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

    private static void Place(RectTransform bar, float x0, float y0, float x1, float y1)
    {
        bar.gameObject.SetActive(x1 > x0 && y1 > y0);
        bar.anchorMin = new Vector2(x0, y0);
        bar.anchorMax = new Vector2(x1, y1);
        bar.offsetMin = bar.offsetMax = Vector2.zero;
    }
}
