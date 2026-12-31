using UnityEngine;

/// <summary>
/// 共用的昼夜环境
/// - 按相同的天空坐标绘制云、日月、倒影与粒子，交互由菜单单独处理
/// </summary>
[DisallowMultipleComponent]
public abstract class DayNightEnvironment : MonoBehaviour
{
    #region 天空配置与运行状态

    [Tooltip("初始时刻，取值 0 到 1")]
    [Header("昼夜时钟（0 午夜，0.5 正午）")]
    [SerializeField, Range(0, 1)] private float initialTime = 0.666f;
    [Tooltip("是否自动推进昼夜")]
    [SerializeField] private bool autoCycle = true;
    [Tooltip("完整昼夜周期的秒数，至少 20 秒")]
    [SerializeField, Min(20)] protected float cycleDurationSeconds = 180;

    [Tooltip("依次绑定基础天空、混合天空、日月、光晕及倒影")]
    [Header("天空与天体")]
    [SerializeField] protected SpriteRenderer sky, blendSky, disc, halo, reflection;
    [Tooltip("晨、昼、暮、夜四幅天空及日月精灵")]
    [SerializeField] protected Sprite dawn, noon, dusk, night, sun, moon;
    [Tooltip("按层移动的云朵")]
    [SerializeField] private SpriteRenderer[] clouds;

    [Tooltip("星点、柔光和风叶精灵")]
    [Header("环境粒子")]
    [SerializeField] private Sprite dot, glimmer, leaf;
    [Tooltip("不接受场景光照的粒子材质")]
    [SerializeField] private Material unlit;

    /// <summary>构图宽高与日月轨迹的水平、垂直半径</summary>
    protected const float Width = 480, Height = 270, RadiusX = 214, RadiusY = 131;
    /// <summary>地平线在营地空间中的高度</summary>
    protected const float Horizon = -19;
    /// <summary>完整一周的弧度</summary>
    protected const float Tau = 2 * Mathf.PI;
    /// <summary>调节日月轨迹的弧顶曲率</summary>
    protected const float ArcPower = 1.85f;

    /// <summary>当前显示时刻与已运行秒数</summary>
    protected float time01, elapsed;
    /// <summary>火星的发射点，按当前视口换算</summary>
    protected Vector3 fireOrigin;
    /// <summary>云朵出发时的局部坐标</summary>
    private Vector3[] cloudOrigins;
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

    /// <summary>各远景的暮色稿和与之逐像素对齐的日照稿</summary>
    private readonly System.Collections.Generic.List<(SpriteRenderer duskLayer, SpriteRenderer dayLayer)> layers = new();
    /// <summary>随当前相机调节的极致档后处理</summary>
    private SceneQuality quality;
    /// <summary>后处理可能在布景创建后才随画质设置挂上相机</summary>
    private Camera environmentCamera;

    #endregion

    #region 时钟与日月

    /// <summary>保存云层基准，首次绑定时建立粒子池</summary>
    /// <param name="camera">当前布景使用的相机</param>
    protected void InitializeSky(Camera camera)
    {
        if (cloudOrigins != null) return;
        environmentCamera = camera;
        time01 = initialTime;
        cloudOrigins = new Vector3[clouds.Length];
        for (int i = 0; i < clouds.Length; i++) cloudOrigins[i] = clouds[i].transform.localPosition;
        SpawnMotes();
    }

    /// <summary>判断时刻是否处于日出到日落之间</summary>
    /// <param name="time">一天中的归一化时刻</param>
    /// <returns>白天返回真</returns>
    private static bool IsDay(float time) => time >= .25f && time < .75f;

    // 天顶处减缓纵向移动，让日月从左往右过境。
    /// <summary>按角度求天体在轨道上的坐标</summary>
    /// <param name="angle">天体相位，单位为弧度</param>
    /// <returns>营地局部坐标</returns>
    protected static Vector2 Orbit(float angle)
    {
        float up = 1 - Mathf.Pow(1 - Mathf.Cos(angle), ArcPower);
        return new Vector2(Mathf.Sin(angle) * RadiusX, Horizon + up * RadiusY);
    }

    /// <summary>推进时钟，交接时保留一帧完全隐没的日月</summary>
    /// <param name="dt">当前环境使用的帧间隔，单位为秒</param>
    /// <param name="hiddenSpeed">天体处于山后时的最低速度倍率</param>
    /// <returns>是否已进入下一段昼夜</returns>
    protected bool AdvanceClock(float dt, float hiddenSpeed = 1)
    {
        if (!autoCycle || dt <= 0) return false;
        float speed = Mathf.Max(hiddenSpeed, 1 + 2 * Ramp(16, -12, disc.transform.localPosition.y));
        float next = Mathf.Repeat(time01 + speed * Mathf.Min(dt, .1f) / Mathf.Max(20, cycleDurationSeconds), 1);
        bool changed = IsDay(next) != IsDay(time01);
        time01 = changed ? (IsDay(next) ? .25f : .75f) : next;
        return changed;
    }

    /// <summary>关卡始终沿自然弧线运行，菜单可重载当前半圈的轨迹</summary>
    /// <param name="angle">以正午或午夜为零点的弧度</param>
    /// <returns>天体在天空中的局部坐标</returns>
    protected virtual Vector2 PositionOnArc(float angle) => Orbit(angle);

    /// <summary>对区间内的采样值进行平滑插值</summary>
    /// <param name="a">区间起点</param>
    /// <param name="b">区间终点</param>
    /// <param name="t">当前采样值</param>
    /// <returns>从零到一的混合系数</returns>
    protected static float Ramp(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

    #endregion

    #region 昼夜绘制与环境着色

    /// <summary>让日照稿继承原层变换，在晨昏之间连续混合，避免双重轮廓</summary>
    /// <param name="layer">原有暮色层</param>
    /// <param name="image">同尺寸、同轴点的日照稿</param>
    protected void BindDayLayer(SpriteRenderer layer, Sprite image)
    {
        if (!image) return;
        var overlay = new GameObject(layer.name + " Day").AddComponent<SpriteRenderer>();
        overlay.transform.SetParent(layer.transform, false);
        overlay.sprite = image;
        overlay.sharedMaterial = layer.sharedMaterial;
        overlay.sortingLayerID = layer.sortingLayerID;
        overlay.sortingOrder = layer.sortingOrder + 1;
        layers.Add((layer, overlay));
    }

    /// <summary>混合天空，绘制天体并更新所在场景的地景与粒子</summary>
    protected void Paint()
    {
        bool day = IsDay(time01);
        float a = Mathf.DeltaAngle(day ? 180 : 0, time01 * 360) * Mathf.Deg2Rad;
        Vector2 pos = PositionOnArc(a);
        float daylightTime = Mathf.Min(time01, 1 - time01);
        float morning = Ramp(.13f, .30f, daylightTime);
        float bright = Ramp(.325f, .39f, daylightTime) * Ramp(4, 82, pos.y);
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

        for (int i = 0; i < clouds.Length; i++)
        {
            Vector3 start = cloudOrigins[i];
            float offset = Mathf.Repeat(start.x + 315 + elapsed * (1.3f + i * .42f), 630) - 315;
            clouds[i].transform.localPosition = new Vector3(Mathf.Round(offset), start.y, 0);
            clouds[i].color = Color.Lerp(new Color(.71f,.71f,.97f,.09f),
                new Color(1,.88f,.82f,.23f + .34f * bright), morning);
        }

        PaintLandscape(morning, bright);
        foreach (var layer in layers)
        {
            // 非过渡期每处只画一层，移动端避免全天叠画两次湖岸。
            layer.duskLayer.enabled = bright < 1;
            layer.dayLayer.enabled = bright > 0;
            layer.dayLayer.color = new Color(1, 1, 1, bright);
        }
        if (layers.Count > 0 && DisplayOptions.Quality == 2)
        {
            if (!quality) quality = environmentCamera.GetComponent<SceneQuality>();
            if (quality) quality.SetForestDaylight(bright);
        }
        AnimateMotes(darkness, bright);
    }

    /// <summary>分别给当前布景的远近层着色</summary>
    /// <param name="morning">晨昏至日间的混合权重</param>
    /// <param name="bright">正午日照权重</param>
    protected abstract void PaintLandscape(float morning, float bright);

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
        int tier = DisplayOptions.Quality;
        for (int i = 0; i < motes.Length; i++)
        {
            ref Mote m = ref motes[i];
            bool visible = tier == 2 || (tier == 0 ? i % 5 != 0 : i >= Leaves || i % 3 == 0);
            if (i >= Leaves) visible &= Mathf.Abs(fireOrigin.x) < Width / 2 + 16;
            else if (i >= Bugs) visible &= bright > .001f;
            else visible &= bright < .999f;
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
