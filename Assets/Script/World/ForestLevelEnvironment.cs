using UnityEngine;

/// <summary>
/// 森林关卡布景
/// - 跟随关卡镜头，湖面在倒影下、岸线在倒影上。只读游戏时钟，不接收指针事件
/// </summary>
[DefaultExecutionOrder(500)]
public sealed class ForestLevelEnvironment : DayNightEnvironment
{
    #region 关卡绑定

    [Tooltip("从左到右的三段远山与湖水")]
    [SerializeField] private SpriteRenderer[] lakes;
    [Tooltip("与湖面逐段对齐的近岸与树林")]
    [SerializeField] private SpriteRenderer[] banks;
    /// <summary>关卡相机</summary>
    private Camera lens;
    /// <summary>世界空间的营火，离开起点后停止显示火星</summary>
    private SpriteRenderer campfire;
    /// <summary>单关提供的静态森林模块，不含角色、道具或界面</summary>
    private SpriteRenderer[] scenery;
    /// <summary>灯光由挂点控制，避免整体着色覆盖微光动画</summary>
    private ModuleGlow[] glows;
    /// <summary>保留布景作者设置的初始着色</summary>
    private Color[] original;
    /// <summary>只有光照发生可见变化时才批量更新植被和地表</summary>
    private int lastShade = -1;

    /// <summary>将相机、营火和本关预热的两套色稿绑定一次</summary>
    /// <param name="camera">关卡相机</param>
    /// <param name="flame">营火精灵，没有营火时可留空</param>
    /// <param name="grove">仅含静态地貌和装饰的关卡实例</param>
    /// <param name="manager">场景资源缓存</param>
    /// <param name="plan">正在使用的森林资源清单</param>
    public void Initialize(Camera camera, SpriteRenderer flame, GameObject grove,
        AddressableManager manager, SceneContent plan)
    {
        if (lens) return;
        lens = camera;
        campfire = flame;
        glows = grove.GetComponentsInChildren<ModuleGlow>(true);
        scenery = System.Array.FindAll(grove.GetComponentsInChildren<SpriteRenderer>(true),
            sprite => !sprite.TryGetComponent<ModuleGlow>(out _));
        original = new Color[scenery.Length];
        for (int i = 0; i < scenery.Length; i++) original[i] = scenery[i].color;
        manager.TryGetCached<Sprite>(plan.Lake, out var lake);
        manager.TryGetCached<Sprite>(plan.Background, out var bank);
        manager.TryGetCached<Sprite>(plan.DayLake, out var dayLake);
        manager.TryGetCached<Sprite>(plan.DayBackground, out var dayBank);
        for (int i = 0; i < banks.Length; i++)
        {
            lakes[i].sprite = lake;
            banks[i].sprite = bank;
            BindDayLayer(lakes[i], dayLake);
            BindDayLayer(banks[i], dayBank);
        }
        InitializeSky(camera);
        FrameLake();
        Paint();
    }

    #endregion

    #region 视差与环境光

    /// <summary>在关卡相机完成跟随后刷新远景，暂停或教学冻结时同步停表</summary>
    private void LateUpdate()
    {
        if (!lens || Time.deltaTime <= 0) return;
        float dt = Time.deltaTime;
        elapsed += dt;
        AdvanceClock(dt);
        FrameLake();
        Paint();
    }

    /// <summary>日月相对屏幕运动，湖岸按原生像素取整后整段循环，避免两层各自舍入</summary>
    private void FrameLake()
    {
        Vector3 p = lens.transform.position;
        transform.position = new Vector3(p.x, p.y, 0);
        float size = lens.orthographicSize;
        transform.localScale = new Vector3(size / 135f, size / 135f, 1);
        // 沿用教学关每屏高 240 个地景像素的取景。湖面顶边比 300 高的岸线低 6 像素。
        const float scale = Height / 240f;
        float offset = Mathf.Repeat(Mathf.Round(-p.x * .06f * 120 / size) + Width / 2, Width) - Width / 2;
        for (int i = 0; i < banks.Length; i++)
        {
            float x = (offset + (i - 1) * Width) * scale;
            banks[i].transform.localPosition = new Vector3(x, -6 * scale, 0);
            lakes[i].transform.localPosition = new Vector3(x, 3 * scale, 0);
        }
        fireOrigin = campfire && campfire.enabled && campfire.gameObject.activeInHierarchy
            ? transform.InverseTransformPoint(campfire.transform.position)
            : new Vector3(Width, 0, 0);
    }

    /// <summary>夜间降低远山亮度，保留可行走边和近景植被的辨识度</summary>
    /// <param name="morning">晨昏至日间的混合权重</param>
    /// <param name="bright">正午日照权重</param>
    protected override void PaintLandscape(float morning, float bright)
    {
        var water = Color.Lerp(new Color(.25f, .34f, .63f), Color.white, morning);
        var forest = Color.Lerp(new Color(.45f, .54f, .79f), Color.white, morning);
        for (int i = 0; i < banks.Length; i++)
        {
            lakes[i].color = water;
            banks[i].color = forest;
        }
        int shade = Mathf.RoundToInt((morning + bright) * 128);
        if (lastShade == shade) return;
        lastShade = shade;
        foreach (var glow in glows) if (glow) glow.SetDaylight(bright);
        var tint = Color.Lerp(new Color(.75f, .81f, .98f), Color.white, morning);
        tint = Color.Lerp(tint, new Color(1, 1, .92f), bright);
        for (int i = 0; i < scenery.Length; i++)
            if (scenery[i]) scenery[i].color = original[i] * tint;
    }

    #endregion
}
