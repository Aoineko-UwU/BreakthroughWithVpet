using UnityEngine;

/// <summary>
/// 营地昼夜环境
/// - 控制日月拖动、昼夜着色、桌宠命中与环境粒子
/// </summary>
public sealed class MenuCampEnvironment : DayNightEnvironment
{
    #region 配置与运行状态

    [Tooltip("湖面、岬角、松林、帐篷、火焰、火光与投影")]
    [Header("湖畔营地")]
    [SerializeField] private SpriteRenderer lake, headlands, pines, tent, fire, fireLight, shadow;
    [Tooltip("睡姿桌宠的定位节点")]
    [SerializeField] private Transform sleeper;

    /// <summary>营地使用的正交相机</summary>
    private Camera viewCamera;
    /// <summary>负责控制背景输入的主菜单</summary>
    private MainMenuView menu;
    /// <summary>上次画面比例</summary>
    private float lastAspect;
    /// <summary>本轮是否沿拖动后确定的弧线运行</summary>
    private bool customArc;
    /// <summary>本轮天体的拖放起点与上一次指针对应的营地坐标</summary>
    private Vector2 arcStart, lastDragPoint;
    /// <summary>拖放起点的相位及本轮轨道的水平半径</summary>
    private float startAngle, arcRadius;
    /// <summary>共用构图的入场计时，桌宠、帐篷和地面保持同一变换</summary>
    private float arrival;
    /// <summary>营地镜头推进比例，零为标题，一为近景</summary>
    public float Approach { get; set; }
    private Vector3 restingOrigin;
    /// <summary>接收环境色的桌宠渲染器</summary>
    private SpriteRenderer petRenderer;
    /// <summary>复用的桌宠材质属性块</summary>
    private MaterialPropertyBlock petLighting;
    /// <summary>营地光照参数编号</summary>
    private static readonly int CampLight = Shader.PropertyToID("_CampLight");
    /// <summary>营地空间参数编号</summary>
    private static readonly int CampSpace = Shader.PropertyToID("_CampSpace");
    /// <summary>正在拖动日月或处于出发流程</summary>
    private bool dragging, departing;
    /// <summary>抓取点相对日月中心的偏移</summary>
    private Vector2 grabOffset;
    /// <summary>锁定发起拖动的手指，避免第二次触摸替换抓取点</summary>
    private int dragFinger = -1;
    /// <summary>拖动天体对应的正午或午夜基准</summary>
    private float grabbedNoon;
    /// <summary>火焰、桌宠、帐篷和投影的初始缩放</summary>
    private Vector3 fireScale, sleeperScale, tentScale, shadowScale;
    /// <summary>桌宠和帐篷的初始高度</summary>
    private float sleepingY, tentY;
    /// <summary>出发动画使用的桌宠节点</summary>
    public Transform Sleeper => sleeper;

    #endregion

    #region 构图与输入

    /// <summary>缓存构图参照并初始化天空和粒子</summary>
    /// <param name="camera">目标相机</param>
    /// <param name="view">与营地关联的菜单视图</param>
    public void Initialize(Camera camera, MainMenuView view)
    {
        var manager = AddressableManager.GetOrCreate();
        var plan = manager.Active ?? SceneContent.ForScene(SceneContent.Menu);
        if (manager.TryGetCached<Sprite>(plan.Background, out var vista)) headlands.sprite = vista;
        if (manager.TryGetCached<Sprite>(plan.Lake, out var water)) lake.sprite = water;
        if (manager.TryGetCached<Sprite>(plan.Trees, out var trees)) pines.sprite = trees;
        reflection.enabled = plan.Theme != "Desert";
        viewCamera = camera;
        restingOrigin = transform.localPosition;
        menu = view;
        if (manager.TryGetCached<Sprite>(plan.DayBackground, out var vistaDay)) BindDayLayer(headlands, vistaDay);
        if (manager.TryGetCached<Sprite>(plan.DayLake, out var waterDay)) BindDayLayer(lake, waterDay);
        if (manager.TryGetCached<Sprite>(plan.DayTrees, out var treesDay)) BindDayLayer(pines, treesDay);
        InitializeSky(camera);
        fireOrigin = fire.transform.localPosition;
        fireScale = fire.transform.localScale;
        petRenderer = sleeper.GetComponent<SpriteRenderer>();
        petLighting = new MaterialPropertyBlock();
        sleeperScale = sleeper.localScale;
        sleepingY = sleeper.localPosition.y;
        tentScale = tent.transform.localScale;
        tentY = tent.transform.localPosition.y;
        shadowScale = shadow.transform.localScale;
        RefreshFraming();
        Paint();
    }

    // 只有相机尺寸改变时才适配。前景和桌宠的纵坐标始终保持相对地面不变。
    /// <summary>根据画面比例调整前景并保持接地点</summary>
    private void RefreshFraming()
    {
        float aspect = viewCamera.aspect;
        float remaining = 1 - Mathf.Clamp01(arrival / 1.48f);
        float unit = viewCamera.orthographicSize * 2 / Height;
        float size = unit * (1 + .055f * remaining * remaining * remaining + .205f * Approach);
        // 单独移动整座营地，篝火、睡袋和影子始终落在同一条地面上。
        transform.localPosition = restingOrigin + new Vector3(-27, 21, 0) * (unit * Approach);
        if (Mathf.Approximately(lastAspect, aspect) && Mathf.Approximately(transform.localScale.y, size))
            return;
        float stretch = aspect * Height / Width;
        transform.localScale = new Vector3(size * stretch, size, 1f);
        // 窄屏缩小营地的物件并以地面为轴缩放，宽屏只拓展风景。
        float fit = Mathf.Min(1, stretch);
        Vector3 scale = new Vector3(fit / stretch, fit, 1);
        GroundedScale(sleeper, sleeperScale, sleepingY, -76, scale);
        GroundedScale(tent.transform, tentScale, tentY, -76, scale);
        shadow.transform.localScale = Vector3.Scale(shadowScale, scale);
        GroundedScale(fire.transform, fireScale, fireOrigin.y, -76, scale);
        lastAspect = aspect;
    }

    /// <summary>以地面为缩放基准同步调整尺寸和高度</summary>
    /// <param name="target">需要调整的前景节点</param>
    /// <param name="original">节点初始缩放</param>
    /// <param name="y">节点起始高度</param>
    /// <param name="ground">接地基准高度</param>
    /// <param name="scale">当前构图缩放</param>
    private static void GroundedScale(Transform target, Vector3 original, float y, float ground, Vector3 scale)
    {
        target.localScale = Vector3.Scale(original, scale);
        Vector3 position = target.localPosition;
        position.y = Mathf.Lerp(ground, y, scale.y);
        target.localPosition = position;
    }

    /// <summary>处理指针操作并推进昼夜时间</summary>
    private void Update()
    {
        if (!viewCamera) return;
        float dt = Time.unscaledDeltaTime;
        elapsed += dt;
        if (!SceneTransit.Covering) arrival += Mathf.Min(dt, .05f);

        bool wasDragging = dragging;
        if (departing || !menu || !menu.AcceptsSkyInput)
            dragging = false;
        else if (dragging)
        {
            if (dragFinger >= 0) TrackFinger();
            else
            {
                if (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))
                    DragTo(Input.mousePosition);
                dragging = Input.GetMouseButton(0);
            }
        }
        else if (Input.touchCount > 0)
        {
            var touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began) Press(touch.position, touch.fingerId);
        }
        else if (Input.GetMouseButtonDown(0)) Press(Input.mousePosition, -1);

        if (!dragging && !wasDragging) AdvanceMenuClock(dt);
    }

    /// <summary>只处理有效视口内的按下事件，按可见天体与桌宠分配输入</summary>
    /// <param name="point">指针位置，单位为屏幕像素</param>
    /// <param name="finger">触点编号，鼠标使用负一</param>
    private void Press(Vector2 point, int finger)
    {
        if (!GameViewport.Contains(point)) return;
        var events = UnityEngine.EventSystems.EventSystem.current;
        if (events && events.IsPointerOverGameObject(finger)) return;
        BeginDrag(point);
        if (dragging) dragFinger = finger;
        else if (HitsSleepingPet(point)) menu.ShowPetLine(viewCamera.WorldToScreenPoint(sleeper.position));
    }

    /// <summary>只跟随最初按下的手指，触点取消或丢失时从最后位置继续</summary>
    private void TrackFinger()
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            var touch = Input.GetTouch(i);
            if (touch.fingerId != dragFinger) continue;
            if (touch.phase != TouchPhase.Canceled) DragTo(touch.position);
            dragging = touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled;
            return;
        }
        dragging = false;
    }

    /// <summary>按构图和时刻更新场景表现</summary>
    private void LateUpdate()
    {
        if (!viewCamera) return;
        RefreshFraming();
        Paint();
    }

    /// <summary>设置归一化时刻并更新场景</summary>
    /// <param name="value">归一化时刻，超出范围时循环</param>
    public void SetTimeOfDay01(float value)
    {
        time01 = Mathf.Repeat(value, 1);
        dragging = false;
        customArc = false;
        if (viewCamera) Paint();
    }

    /// <summary>标记出发状态并结束拖拽</summary>
    public void Depart()
    {
        departing = true;
        dragging = false;
        shadow.enabled = false;
        sleeper.GetComponent<Animator>().Play("Wake", 0, 0);
    }

    /// <summary>在睡袋和头部的两个椭圆内判断点击，坐标跟随角色实际缩放。</summary>
    /// <param name="pointer">屏幕像素位置</param>
    /// <returns>是否命中睡姿的可见轮廓</returns>
    private bool HitsSleepingPet(Vector2 pointer)
    {
        Vector2 local = ToCamp(pointer) - (Vector2)sleeper.localPosition;
        local /= (Vector2)sleeper.localScale;
        var blanket = (local - new Vector2(-.88f, -3.22f)) / new Vector2(3.84f, 1.56f);
        var face = (local - new Vector2(2.68f, -2.53f)) / new Vector2(1.9f, 2.04f);
        return blanket.sqrMagnitude <= 1 || face.sqrMagnitude <= 1;
    }

    /// <summary>失焦时取消正在进行的拖动</summary>
    /// <param name="focused">窗口是否获得焦点</param>
    private void OnApplicationFocus(bool focused)
    {
        if (!focused) dragging = false;
    }

    #endregion

    #region 日月轨道与拖拽

    /// <summary>将屏幕像素位置换算为营地坐标</summary>
    /// <param name="screen">指针的屏幕像素坐标</param>
    /// <returns>营地局部坐标</returns>
    private Vector2 ToCamp(Vector2 screen)
    {
        Vector3 point = new Vector3(screen.x, screen.y, transform.position.z - viewCamera.transform.position.z);
        return transform.InverseTransformPoint(viewCamera.ScreenToWorldPoint(point));
    }

    // 只命中当前可见的圆盘。按下时保留抓取偏移，避免点在边缘时跳时。
    /// <summary>检查指针是否命中日月并记录抓取偏移</summary>
    /// <param name="screen">指针的屏幕像素坐标</param>
    private void BeginDrag(Vector2 screen)
    {
        if (!GameViewport.Contains(screen) || !menu.AcceptsSkyInput || departing || disc.color.a < .05f) return;
        Vector2 delta = ToCamp(screen) - (Vector2)disc.transform.localPosition;
        delta.x *= transform.localScale.x / transform.localScale.y;
        if (delta.sqrMagnitude > 24 * 24) return;
        grabOffset = ToCamp(screen) - (Vector2)disc.transform.localPosition;
        grabbedNoon = disc.sprite == sun ? .5f : 0;
        lastDragPoint = disc.transform.localPosition;
        dragging = true;
    }

    /// <summary>按当前时刻更新位置，昼夜交替只发生在天体落到山后时</summary>
    /// <param name="dt">本帧经过的真实秒数</param>
    private void AdvanceMenuClock(float dt)
    {
        float y = disc.transform.localPosition.y;
        // 低于山脚后加快不可见的行程，避免把天体放到地下后长时间看不见下一轮。
        float speed = 1 + 2 * Ramp(16, -12, y);
        if (customArc && arcStart.y <= Horizon)
        {
            float hiddenSeconds = (.25f - startAngle / Tau) * cycleDurationSeconds;
            speed = Mathf.Lerp(speed, Mathf.Max(1, hiddenSeconds / 5), Ramp(Horizon + 6, Horizon, y));
        }
        if (AdvanceClock(dt, speed)) customArc = false;
    }

    /// <summary>求经过拖放点的顺时针弧线，日落前横坐标只向右推进</summary>
    /// <param name="angle">以正午或午夜为零点的当前相位</param>
    /// <returns>本轮天体的营地局部坐标</returns>
    protected override Vector2 PositionOnArc(float angle)
    {
        if (dragging) return lastDragPoint;
        if (!customArc) return Orbit(angle);
        float t = Mathf.InverseLerp(startAngle, Mathf.PI * .5f, angle);
        // 西半边直接下落，东半边保留升起的弧度。轨迹终点位于山后。
        float east = Mathf.Clamp01(-arcStart.x / RadiusX);
        float lift = east * Mathf.Max(0, 110 - .8f * Mathf.Max(0, arcStart.y));
        float ground = Mathf.Min(Horizon, arcStart.y);
        float y = Mathf.Lerp(arcStart.y, ground, t * t) + 4 * t * (1 - t) * lift;
        return new Vector2(arcRadius * Mathf.Sin(angle), y);
    }

    /// <summary>通过指针位置重定当前半圈的弧线，拖到屏幕边缘仍保留落山行程</summary>
    /// <param name="screen">指针的屏幕像素坐标</param>
    private void DragTo(Vector2 screen)
    {
        if (!dragging) return;
        Vector2 point = ToCamp(screen) - grabOffset;
        if ((point - lastDragPoint).sqrMagnitude < .0001f) return;
        arcStart = lastDragPoint = point;
        // 不能把右边界截成 asin(1)，该相位已经属于下一轮的左端。
        arcRadius = Mathf.Max(RadiusX, Mathf.Abs(point.x) + 24);
        startAngle = Mathf.Asin(point.x / arcRadius);
        time01 = Mathf.Repeat(grabbedNoon + startAngle / Tau, 1);
        customArc = true;
    }

    #endregion

    #region 营地着色

    /// <summary>为湖畔、营地和桌宠更新光照</summary>
    /// <param name="morning">晨昏至日间的混合权重</param>
    /// <param name="bright">正午日照权重</param>
    protected override void PaintLandscape(float morning, float bright)
    {
        Color far = Color.Lerp(new Color(.25f,.34f,.63f), Color.white, morning);
        lake.color = far;
        headlands.color = lake.sprite ? far : Color.Lerp(far, new Color(.66f,1,1), bright);
        pines.color = Color.Lerp(new Color(.56f,.63f,.81f), Color.white, morning);
        tent.color = Color.Lerp(new Color(.87f,.78f,.89f), Color.white, morning);

        float flicker = Mathf.Sin(elapsed * 11) + Mathf.Sin(elapsed * 17);
        fireLight.color = new Color(1,.42f,.1f,(.29f + .045f*flicker) * (1 - bright*.68f));
        LightCamp(1 - morning, bright, flicker);
    }

    /// <summary>根据明暗和篝火闪烁更新营地光色</summary>
    /// <param name="darkness">夜色权重</param>
    /// <param name="bright">日照权重</param>
    /// <param name="flicker">火光闪烁系数</param>
    private void LightCamp(float darkness, float bright, float flicker)
    {
        // 用同一套营地坐标计算光源，角色起身或离开时营火仍固定在原处。
        Vector3 flame = transform.TransformPoint(fireOrigin);
        int tier = DisplayOptions.Quality;
        shadow.color = new Color(.045f,.026f,.092f, tier == 1 ? .52f : tier == 2 ? 1 : .9f);
        if (tier == 1) flicker = 0;
        petRenderer.GetPropertyBlock(petLighting);
        petLighting.SetVector(CampSpace, new Vector4(flame.x, flame.y,
            1 / transform.localScale.x, 1 / transform.localScale.y));
        petLighting.SetVector(CampLight, new Vector4(darkness, bright, (tier == 1 ? .52f : tier == 2 ? 1.2f : 1) + flicker * .055f, 0));
        petRenderer.SetPropertyBlock(petLighting);
    }

    #endregion
}
