using UnityEngine;

/// <summary>固定营地。美术和桌宠同属 480 × 270 的预制体坐标系，菜单相机保持静止。</summary>
[DisallowMultipleComponent]
public sealed class MenuCampEnvironment : MonoBehaviour
{
    [Header("昼夜时钟（0 午夜，0.5 正午）")]
    [SerializeField, Range(0, 1)] private float initialTime = 0.666f;
    [SerializeField] private bool autoCycle = true;
    [SerializeField, Min(20)] private float cycleDurationSeconds = 180;

    [Header("天空与天体")]
    [SerializeField] private SpriteRenderer sky, blendSky, disc, halo, reflection;
    [SerializeField] private Sprite dawn, noon, dusk, night, sun, moon;
    [SerializeField] private SpriteRenderer[] clouds;
    [Header("湖畔营地")]
    [SerializeField] private SpriteRenderer lake, headlands, pines, tent, fire, fireLight, shadow;
    [SerializeField] private Transform sleeper;
    [Header("环境粒子")]
    [SerializeField] private Sprite dot, glimmer, leaf;
    [SerializeField] private Material unlit;

    private const float Width = 480, Height = 270, RadiusX = 214, RadiusY = 131;
    private const float Horizon = -19;
    private const float Tau = 2 * Mathf.PI;
    private const float ArcPower = 1.85f;

    private Camera viewCamera;
    private MainMenuView menu;
    private float time01, elapsed, lastAspect;
    private float heightOffset, offsetStartAngle;
    private SpriteRenderer petRenderer;
    private MaterialPropertyBlock petLighting;
    private static readonly int CampLight = Shader.PropertyToID("_CampLight");
    private static readonly int CampSpace = Shader.PropertyToID("_CampSpace");
    private bool dragging, departing;
    private Vector2 grabOffset;
    private float grabbedNoon;
    private Vector3[] cloudOrigins;
    private Vector3 fireOrigin, fireScale, sleeperScale, tentScale, shadowScale;
    private float sleepingY, tentY;
    private readonly Mote[] motes = new Mote[62];
    private struct Mote
    {
        public SpriteRenderer core, glow;
        public float x, y, phase, speed;
    }

    public float CurrentTime01 => time01;
    public Transform Sleeper => sleeper;

    public void Initialize(Camera camera, MainMenuView view)
    {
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
    private void RefreshFraming()
    {
        float aspect = viewCamera.aspect;
        float size = viewCamera.orthographicSize * 2 / Height;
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

    private static void GroundedScale(Transform target, Vector3 original, float y, float ground, Vector3 scale)
    {
        target.localScale = Vector3.Scale(original, scale);
        Vector3 position = target.localPosition;
        position.y = Mathf.Lerp(ground, y, scale.y);
        target.localPosition = position;
    }

    private void Update()
    {
        if (!viewCamera) return;
        float dt = Time.unscaledDeltaTime;
        elapsed += dt;

        if (departing || !menu || !menu.AcceptsSkyInput)
            dragging = false;
        else if (Input.GetMouseButtonDown(0))
        {
            Vector2 pointer = Input.mousePosition;
            if (GameViewport.Contains(pointer))
            {
                // 同一按下事件优先交给天体，睡袋的透明留白不能触发对白。
                BeginDrag(pointer);
                if (!dragging && HitsSleepingPet(pointer))
                    menu.ShowPetLine(viewCamera.WorldToScreenPoint(sleeper.position));
            }
        }
        else if (dragging)
        {
            if (Input.GetMouseButton(0) || Input.GetMouseButtonUp(0))
                DragTo(Input.mousePosition);
            dragging = Input.GetMouseButton(0);
        }

        if (dragging) return;
        if (autoCycle)
        {
            float speed = 1 + 2 * Ramp(16, -12, disc.transform.localPosition.y);
            float next = Mathf.Repeat(time01 + speed * dt / cycleDurationSeconds, 1);
            if (IsDay(time01) != IsDay(next)) heightOffset = 0;
            time01 = next;
        }
    }

    // 在 Cinemachine 确定正交尺寸之后统一落位，兼容非整数倍率窗口。
    private void LateUpdate()
    {
        if (!viewCamera) return;
        RefreshFraming();
        Paint();
    }

    public void SetTimeOfDay01(float value)
    {
        time01 = Mathf.Repeat(value, 1);
        heightOffset = 0;
        if (viewCamera) Paint();
    }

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

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) dragging = false;
    }

    private static bool IsDay(float time) => time >= .25f && time < .75f;

    // 天顶附近的自然轨迹从固定标题上方通过。
    private static Vector2 Orbit(float angle)
    {
        float up = 1 - Mathf.Pow(1 - Mathf.Cos(angle), ArcPower);
        return new Vector2(Mathf.Sin(angle) * RadiusX, Horizon + up * RadiusY);
    }

    private Vector2 ToCamp(Vector2 screen)
    {
        Vector2 uv = viewCamera.ScreenToViewportPoint(screen);
        return new Vector2((uv.x - .5f) * Width, (uv.y - .5f) * Height);
    }

    // 只命中当前可见的圆盘。按下时保留抓取偏移，避免点在边缘时跳时。
    private void BeginDrag(Vector2 screen)
    {
        if (!GameViewport.Contains(screen) || !menu.AcceptsSkyInput || departing || disc.color.a < .05f) return;
        Vector2 delta = ToCamp(screen) - (Vector2)disc.transform.localPosition;
        delta.x *= transform.localScale.x / transform.localScale.y;
        if (delta.sqrMagnitude > 24 * 24) return;
        grabOffset = ToCamp(screen) - (Vector2)disc.transform.localPosition;
        grabbedNoon = disc.sprite == sun ? .5f : 0;
        dragging = true;
    }

    // 横向决定时刻，纵向独立决定高度。拖过山脊可衔接另一半昼夜。
    private void DragTo(Vector2 screen)
    {
        if (!dragging || !GameViewport.Contains(screen)) return;
        Vector2 p = ToCamp(screen) - grabOffset;
        if ((p - (Vector2)disc.transform.localPosition).sqrMagnitude < .0001f) return;
        // 弧线两端靠近山脊时保留原始横坐标，避免轻点或松手改变时间。
        float limit = Mathf.Lerp(1, .987f, Ramp(0, 24, p.y));
        float x = Mathf.Clamp(p.x / RadiusX, -limit, limit);
        float angle = Mathf.Asin(x);
        float below = Ramp(Mathf.Min(2, Orbit(angle).y), Horizon, p.y);
        float edge = (x < 0 ? -1 : 1) * Mathf.PI * .5f;
        angle = Mathf.Lerp(angle, edge, below);
        if (p.y < Horizon)
        {
            // 从左、右侧拖到下半圈分别进入前一个或后一个半日。
            float depth = (Horizon - p.y) / RadiusY;
            angle = edge + Mathf.Sign(edge) * Mathf.Atan2(depth, Mathf.Max(.08f, Mathf.Abs(x)));
        }
        time01 = Mathf.Repeat(grabbedNoon + angle / Tau, 1);
        offsetStartAngle = angle;
        heightOffset = (Mathf.Min(113, p.y) - Orbit(angle).y) * (1 - below);
    }

    // 松开后立刻沿顺时针方向走，保留落点的高度差并逐渐汇入自然轨迹。
    private Vector2 DiscPosition(float angle)
    {
        Vector2 p = Orbit(angle);
        float end = Mathf.Min(offsetStartAngle + .85f, Mathf.PI * .5f);
        float remaining = 1 - Ramp(offsetStartAngle, end, angle);
        p.y = Mathf.Min(113, p.y + heightOffset * remaining);
        return p;
    }

    private static float Ramp(float a, float b, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

    private void Paint()
    {
        bool day = IsDay(time01);
        float a = Mathf.DeltaAngle(day ? 180 : 0, time01 * 360) * Mathf.Deg2Rad;
        Vector2 pos = DiscPosition(a);
        float daylightTime = Mathf.Min(time01, 1 - time01);
        float morning = Ramp(.13f, .30f, daylightTime);
        float bright = Ramp(.335f, .47f, daylightTime) * Ramp(5, 96, pos.y);
        float darkness = 1 - morning;
        Sprite twilight = time01 < .5f ? dawn : dusk;
        sky.sprite = daylightTime < .32f ? night : twilight;
        blendSky.sprite = daylightTime < .32f ? twilight : noon;
        blendSky.color = new Color(1, 1, 1, daylightTime < .32f ? morning : bright);

        float visible = Ramp(0, .15f, Mathf.Cos(a));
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

        MapTimeOfDay period = darkness > .62f ? MapTimeOfDay.Midnight :
            bright > .4f ? MapTimeOfDay.Noon : MapTimeOfDay.Sunset;
        if (MapManager.Instance && MapManager.Instance.CurrentTime != period)
            MapManager.Instance.SetTimeOfDay(period, .6f);
    }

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

    private const int Stars = 32, Bugs = 50, Leaves = 58;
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
}
