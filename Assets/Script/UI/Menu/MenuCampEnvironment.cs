using UnityEngine;

/// <summary>
/// 营地昼夜环境
/// - 控制日月拖动、昼夜着色、桌宠命中与环境粒子
/// </summary>
[DisallowMultipleComponent]
public sealed class MenuCampEnvironment : MonoBehaviour
{
    #region 配置与运行状态

    [Tooltip("初始时刻，取值 0 到 1")]
    [Header("昼夜时钟（0 午夜，0.5 正午）")]
    [SerializeField, Range(0, 1)] private float initialTime = 0.666f;
    [Tooltip("是否自动推进昼夜")]
    [SerializeField] private bool autoCycle = true;
    [Tooltip("完整昼夜周期的秒数，至少 20 秒")]
    [SerializeField, Min(20)] private float cycleDurationSeconds = 180;

    [Tooltip("依次绑定基础天空、混合天空、日月、光晕及倒影")]
    [Header("天空与天体")]
    [SerializeField] private SpriteRenderer sky, blendSky, disc, halo, reflection;
    [Tooltip("晨、昼、暮、夜四幅天空及日月精灵")]
    [SerializeField] private Sprite dawn, noon, dusk, night, sun, moon;
    [Tooltip("按层移动的云朵")]
    [SerializeField] private SpriteRenderer[] clouds;
    [Tooltip("湖面、岬角、松林、帐篷、火焰、火光与投影")]
    [Header("湖畔营地")]
    [SerializeField] private SpriteRenderer lake, headlands, pines, tent, fire, fireLight, shadow;
    [Tooltip("睡姿桌宠的定位节点")]
    [SerializeField] private Transform sleeper;
    [Tooltip("星点、柔光和风叶精灵")]
    [Header("环境粒子")]
    [SerializeField] private Sprite dot, glimmer, leaf;
    [Tooltip("不接受场景光照的粒子材质")]
    [SerializeField] private Material unlit;

    /// <summary>构图宽高与日月轨迹的水平、垂直半径</summary>
    private const float Width = 480, Height = 270, RadiusX = 214, RadiusY = 131;
    /// <summary>地平线在营地空间中的高度</summary>
    private const float Horizon = -19;
    /// <summary>完整一周的弧度</summary>
    private const float Tau = 2 * Mathf.PI;
    /// <summary>调节日月轨迹的弧顶曲率</summary>
    private const float ArcPower = 1.85f;

    /// <summary>营地使用的正交相机</summary>
    private Camera viewCamera;
    /// <summary>负责控制背景输入的主菜单</summary>
    private MainMenuView menu;
    /// <summary>当前时刻、动画累计时间与上次画面比例</summary>
    private float time01, elapsed, lastAspect;
    /// <summary>本轮是否沿拖动后确定的弧线运行</summary>
    private bool customArc;
    /// <summary>本轮天体的拖放起点与上一次指针对应的营地坐标</summary>
    private Vector2 arcStart, lastDragPoint;
    /// <summary>拖放起点的相位及本轮轨道的水平半径</summary>
    private float startAngle, arcRadius;
    /// <summary>共用构图的入场计时，桌宠、帐篷和地面保持同一变换</summary>
    private float arrival;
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
    /// <summary>各云层的起始位置</summary>
    private Vector3[] cloudOrigins;
    /// <summary>火焰原点与火焰、桌宠、帐篷和投影的初始缩放</summary>
    private Vector3 fireOrigin, fireScale, sleeperScale, tentScale, shadowScale;
    /// <summary>桌宠和帐篷的初始高度</summary>
    private float sleepingY, tentY;
    /// <summary>复用的星点、萤火虫和风叶集合</summary>
    private readonly Mote[] motes = new Mote[62];
    /// <summary>
    /// 营地粒子
    /// - 保存亮点、光晕和运动参数
    /// </summary>
    private struct Mote
    {
        /// <summary>粒子主体与可选光晕</summary>
        public SpriteRenderer core, glow;
        /// <summary>起始坐标、相位与速度</summary>
        public float x, y, phase, speed;
    }

    /// <summary>当前时刻，按一天归一化</summary>
    public float CurrentTime01 => time01;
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
        menu = view;
        time01 = initialTime;
        cloudOrigins = new Vector3[clouds.Length];
        for (int i = 0; i < clouds.Length; i++) cloudOrigins[i] = clouds[i].transform.localPosition;
        fireOrigin = fire.transform.localPosition;
        fireScale = fire.transform.localScale;
        petRenderer = sleeper.GetComponent<SpriteRenderer>();
        petLighting = new MaterialPropertyBlock();
        sleeperScale = sleeper.localScale;
        sleepingY = sleeper.localPosition.y;
        tentScale = tent.transform.localScale;
        tentY = tent.transform.localPosition.y;
        shadowScale = shadow.transform.localScale;
        SpawnMotes();
        RefreshFraming();
        Paint();
    }

    // 只有相机尺寸改变时才适配。前景和桌宠的纵坐标始终保持相对地面不变。
    /// <summary>根据画面比例调整前景并保持接地点</summary>
    private void RefreshFraming()
    {
        float aspect = viewCamera.aspect;
        float remaining = 1 - Mathf.Clamp01(arrival / 1.48f);
        float size = viewCamera.orthographicSize * 2 / Height * (1 + .055f * remaining * remaining * remaining);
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

        if (!dragging && !wasDragging) AdvanceClock(dt);
    }

    /// <summary>只处理有效视口内的按下事件，按可见天体与桌宠分配输入</summary>
    /// <param name="point">指针位置，单位为屏幕像素</param>
    /// <param name="finger">触点编号，鼠标使用负一</param>
    private void Press(Vector2 point, int finger)
    {
        if (!GameViewport.Contains(point)) return;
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

    /// <summary>判断时刻是否处于日出到日落之间</summary>
    /// <param name="time">一天中的归一化时刻</param>
    /// <returns>白天返回真</returns>
    private static bool IsDay(float time) => time >= .25f && time < .75f;

    // 天顶附近的自然轨迹从固定标题上方通过。
    /// <summary>按角度求天体在轨道上的坐标</summary>
    /// <param name="angle">天体相位，单位为弧度</param>
    /// <returns>营地局部坐标</returns>
    private static Vector2 Orbit(float angle)
    {
        float up = 1 - Mathf.Pow(1 - Mathf.Cos(angle), ArcPower);
        return new Vector2(Mathf.Sin(angle) * RadiusX, Horizon + up * RadiusY);
    }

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
    private void AdvanceClock(float dt)
    {
        if (!autoCycle) return;
        float y = disc.transform.localPosition.y;
        // 低于山脚后加快不可见的行程，避免把天体放到地下后长时间看不见下一轮。
        float speed = 1 + 2 * Ramp(16, -12, y);
        if (customArc && arcStart.y <= Horizon)
        {
            float hiddenSeconds = (.25f - startAngle / Tau) * cycleDurationSeconds;
            speed = Mathf.Lerp(speed, Mathf.Max(1, hiddenSeconds / 5), Ramp(Horizon + 6, Horizon, y));
        }
        float next = Mathf.Repeat(time01 + speed * Mathf.Min(dt, .1f) / cycleDurationSeconds, 1);
        if (IsDay(next) != IsDay(time01))
        {
            // 长帧也要经过完全隐没的交接帧，避免把地下的加速度带到下一次升起。
            next = IsDay(next) ? .25f : .75f;
            customArc = false;
        }
        time01 = next;
    }

    /// <summary>求经过拖放点的顺时针弧线，日落前横坐标只向右推进</summary>
    /// <param name="angle">以正午或午夜为零点的当前相位</param>
    /// <returns>本轮天体的营地局部坐标</returns>
    private Vector2 PositionOnArc(float angle)
    {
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

    /// <summary>对区间内的采样值进行平滑插值</summary>
    /// <param name="a">区间起点</param>
    /// <param name="b">区间终点</param>
    /// <param name="t">当前采样值</param>
    /// <returns>从零到一的混合系数</returns>
    private static float Ramp(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

    #endregion

    #region 昼夜绘制与环境着色

    /// <summary>按时刻绘制天空、天体、云层和地景</summary>
    private void Paint()
    {
        bool day = IsDay(time01);
        float a = Mathf.DeltaAngle(day ? 180 : 0, time01 * 360) * Mathf.Deg2Rad;
        Vector2 pos = dragging ? lastDragPoint : PositionOnArc(a);
        float daylightTime = Mathf.Min(time01, 1 - time01);
        float morning = Ramp(.13f, .30f, daylightTime);
        float bright = Ramp(.335f, .47f, daylightTime) * Ramp(5, 96, pos.y);
        float darkness = 1 - morning;
        Sprite twilight = time01 < .5f ? dawn : dusk;
        sky.sprite = daylightTime < .32f ? night : twilight;
        blendSky.sprite = daylightTime < .32f ? twilight : noon;
        blendSky.color = new Color(1, 1, 1, daylightTime < .32f ? morning : bright);

        // 圆盘与光晕始终使用预制体的天空层，云、山、树林及营地自然遮挡天体。
        float visible = Ramp(Horizon, Horizon + 16, pos.y) * Ramp(0, .08f, Mathf.Cos(a));
        disc.sprite = day ? sun : moon;
        disc.color = new Color(1, 1, 1, visible);
        disc.transform.localPosition = halo.transform.localPosition = pos;
        float aspect = transform.localScale.x / transform.localScale.y;
        disc.transform.localScale = new Vector3(.88f / aspect, .88f, 1);
        Color light = day ? new Color(1, .72f, .33f) : new Color(.57f, .8f, 1);
        light.a = visible * (day ? .44f : .27f);
        halo.color = light;
        halo.transform.localScale = new Vector3(1.78f / aspect, 1.78f, 1);
        reflection.transform.localPosition = new Vector3(pos.x + Mathf.Round(2*Mathf.Sin(elapsed)), -45, 0);
        light.a = visible * (.38f + .08f * Mathf.Sin(elapsed * 2));
        reflection.color = light;

        Color far = Color.Lerp(new Color(.25f,.34f,.63f), Color.white, morning);
        lake.color = Color.Lerp(far, new Color(.59f,1,1), bright);
        headlands.color = Color.Lerp(far, new Color(.66f,1,1), bright);
        pines.color = Color.Lerp(new Color(.56f,.63f,.81f), Color.white, morning);
        tent.color = Color.Lerp(new Color(.87f,.78f,.89f), Color.white, morning);

        for (int i = 0; i < clouds.Length; i++)
        {
            Vector3 start = cloudOrigins[i];
            float offset = Mathf.Repeat(start.x + 315 + elapsed * (1.3f + i * .42f), 630) - 315;
            clouds[i].transform.localPosition = new Vector3(Mathf.Round(offset), start.y, 0);
            clouds[i].color = Color.Lerp(new Color(.71f,.71f,.97f,.09f),
                new Color(1,.88f,.82f,.23f + .34f * bright), morning);
        }

        float flicker = Mathf.Sin(elapsed * 11) + Mathf.Sin(elapsed * 17);
        fireLight.color = new Color(1,.42f,.1f,(.29f + .045f*flicker) * (1 - bright*.68f));
        LightCamp(darkness, bright, flicker);
        AnimateMotes(darkness, bright);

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

    #region 星空与环境粒子

    /// <summary>创建指定层次的环境粒子</summary>
    /// <param name="label">粒子节点名称</param>
    /// <param name="sprite">粒子精灵</param>
    /// <param name="order">层内排序序号</param>
    /// <param name="size">粒子大小</param>
    /// <returns>新建的粒子渲染器</returns>
    private SpriteRenderer Particle(string label, Sprite sprite, int order, float size)
    {
        var sr = new GameObject(label).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(transform, false);
        sr.transform.localScale = Vector3.one * size;
        sr.sortingLayerID = sky.sortingLayerID;
        sr.sortingOrder = order;
        sr.sharedMaterial = unlit;
        sr.sprite = sprite;
        return sr;
    }

    /// <summary>星空、萤火虫和风叶在粒子数组中的分组边界</summary>
    private const int Stars = 32, Bugs = 50, Leaves = 58;
    /// <summary>使用独立随机源建立可复用的粒子</summary>
    private void SpawnMotes()
    {
        var random = new System.Random(2145);
        float R() => (float)random.NextDouble();
        for (int i = 0; i < motes.Length; i++)
        {
            ref Mote m = ref motes[i];
            m.x = R()*Width - Width/2;
            m.y = R()*118 + 15;
            m.speed = .65f + R();
            m.phase = R()*Tau;
            if (i < Stars)
                m.core = Particle("Star", i%6 == 0 ? glimmer : dot, -90, i%6 == 0 ? .72f : 1);
            else if (i < Bugs)
            {
                m.y = -60 + R()*111;
                m.core = Particle("Firefly", dot, -6, 1.5f);
                m.glow = Particle("Light", halo.sprite, -7, .18f);
            }
            else if (i < Leaves)
                m.core = Particle("Wind", leaf, -6, .7f);
            else m.core = Particle("Ember", dot, -5, 1);
        }
    }

    /// <summary>按明暗程度更新各类粒子的位置和可见度</summary>
    /// <param name="darkness">夜色权重</param>
    /// <param name="bright">日照权重</param>
    private void AnimateMotes(float darkness, float bright)
    {
        for (int i = 0; i < motes.Length; i++)
        {
            ref Mote m = ref motes[i];
            int tier = DisplayOptions.Quality;
            bool visible = tier == 2 || (tier == 0 ? i % 5 != 0 : i >= Leaves || i % 3 == 0);
            m.core.enabled = visible;
            if (m.glow) m.glow.enabled = visible && tier != 1;
            if (!visible) continue;
            float t = m.phase + elapsed * m.speed;
            float x = m.x, y = m.y;
            Color color;
            if (i < Stars)
                color = new Color(1,.94f,.77f,(.22f + .75f*darkness)*(.68f+.32f*Mathf.Cos(t))*(1-bright));
            else if (i < Bugs)
            {
                x += 9*Mathf.Cos(t*.47f);
                y += 7*Mathf.Sin(t*.63f);
                float pulse = (.54f + .46f*Mathf.Sin(t*1.4f))*(1-bright);
                color = new Color(1,.94f,.52f,pulse);
                m.glow.color = new Color(1,.71f,.16f,pulse*.42f);
                m.glow.transform.localPosition = new Vector3(x,y,0);
            }
            else if (i < Leaves)
            {
                x = Mathf.Repeat(m.x + elapsed*m.speed*22, 500)-250;
                y = 19 - i%8*10 + 9*Mathf.Sin(t);
                color = new Color(1,1,1,bright*.86f);
                m.core.flipY = Mathf.Sin(t*2)>0;
            }
            else
            {
                float age = Mathf.Repeat(t*.47f, 1);
                x = fireOrigin.x + 4*Mathf.Sin(t*2) + age*7;
                y = fireOrigin.y + age*28;
                color = new Color(1,.77f,.29f,1-age);
            }
            m.core.transform.localPosition = new Vector3(x,y,0);
            m.core.color = color;
        }
    }

    #endregion
}
