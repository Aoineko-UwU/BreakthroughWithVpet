using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 背景控制器
/// - 围绕目标拼接背景，生成渐变天空，并按地图配置维护环境粒子
/// </summary>
[DisallowMultipleComponent]
public sealed class BackgroundControl : MonoBehaviour
{
    #region 配置

    /// <summary>
    /// 天空色板
    /// - 为一个地图时段提供天空渐变和远景颜色
    /// </summary>
    [Serializable]
    public struct SkyPalette
    {
        [Tooltip("天空顶部的颜色")] public Color top;
        [Tooltip("地平线附近的颜色")] public Color horizon;
        [Tooltip("背景图像的着色倍率；白色保持原色。自动保留原图透明度")]
        public Color backgroundTint;
    }

    /// <summary>
    /// 环境粒子规则
    /// - 配置该类粒子的生成范围、频率和存活限制
    /// </summary>
    [Serializable]
    public sealed class ParticleRule
    {
        [Tooltip("环境粒子或云朵的预制体")] public GameObject prefab;
        [Tooltip("该类型允许同时存在的实例数"), Min(0)] public int maxAlive = 2;
        [Tooltip("两次尝试生成之间的秒数"), Min(0.1f)] public float spawnInterval = 8f;
        [Tooltip("相对目标的随机水平偏移范围")]
        public Vector2 horizontalRange = new Vector2(-12f, 12f);
        [Tooltip("相对目标的随机垂直偏移范围")]
        public Vector2 verticalRange = new Vector2(0f, 6f);
        [Tooltip("实例在对象池外存活的最长秒数；0 表示只在离开目标附近时回收"), Min(0f)]
        public float lifetime = 20f;
    }

    /// <summary>供生成背景块的原图，运行时隐藏，不会销毁预制体中的模板</summary>
    [Tooltip("单张背景精灵模板；脚本围绕目标复制、拼接并回收背景块")]
    [SerializeField] private SpriteRenderer backgroundTemplate;

    [Tooltip("按相机高度等比铺图，镜头缩放时保持山脊和地平线在画面中的高度")]
    [SerializeField] private bool fitPanorama;

    [Tooltip("场景横移时远景的跟随比例，0 表示静止，1 表示跟随地形"), Range(0, 1)]
    [SerializeField] private float parallax = .18f;

    [Tooltip("渐变天空使用的 URP 2D 非受光材质，需由项目资源直接引用以支持移动端构建")]
    [SerializeField] private Material skyUnlitMaterial;

    /// <summary>不由场景控制器指定目标时使用的跟随对象</summary>
    [Tooltip("需要背景覆盖的目标；留空时使用当前主相机")]
    [SerializeField] private Transform followTarget;

    /// <summary>可视宽度的来源，也用于让天空填满屏幕</summary>
    [Tooltip("负责显示背景的正交相机；留空时使用 Camera.main")]
    [SerializeField] private Camera viewCamera;

    [Tooltip("视野左右额外预生成的背景块数量"), Range(0, 3)]
    [SerializeField] private int preloadTiles = 1;

    [Tooltip("没有相机时，以目标为中心维持背景的半径"), Min(1f)]
    [SerializeField] private float fallbackHalfWidth = 12f;

    [Tooltip("进入地图时默认使用的天空时段")]
    [SerializeField] private MapTimeOfDay initialTime = MapTimeOfDay.Noon;

    /// <summary>地图预制体配置的默认时段</summary>
    public MapTimeOfDay InitialTime => initialTime;

    /// <summary>当前背景精灵着色，供其他非受光材质读取</summary>
    public Color CurrentBackgroundTint => ready ? currentPalette.backgroundTint : GetPalette(initialTime).backgroundTint;

    [Tooltip("正午天空与背景着色")]
    [SerializeField] private SkyPalette noon = new SkyPalette
    {
        top = new Color(0.40f, 0.69f, 0.86f),
        horizon = new Color(0.78f, 0.89f, 0.91f),
        backgroundTint = Color.white
    };

    [Tooltip("黄昏天空与背景着色")]
    [SerializeField] private SkyPalette sunset = new SkyPalette
    {
        top = new Color(0.40f, 0.36f, 0.61f),
        horizon = new Color(0.96f, 0.62f, 0.40f),
        backgroundTint = new Color(0.90f, 0.73f, 0.76f)
    };

    [Tooltip("半夜天空与背景着色")]
    [SerializeField] private SkyPalette midnight = new SkyPalette
    {
        top = new Color(0.04f, 0.08f, 0.19f),
        horizon = new Color(0.14f, 0.21f, 0.35f),
        backgroundTint = new Color(0.38f, 0.47f, 0.66f)
    };

    [Tooltip("当前地图的环境粒子规则；可添加多种，空数组表示暂不生成")]
    [SerializeField] private ParticleRule[] particles = Array.Empty<ParticleRule>();

    [Tooltip("粒子超出目标此距离时回收，防止长时间移动后不断积累"), Min(1f)]
    [SerializeField] private float particleCullDistance = 30f;

    #endregion

    #region 运行状态

    /// <summary>天空渐变的纵向采样数</summary>
    private const int SkyHeight = 128;
    /// <summary>背景复用块的数量上限</summary>
    private const int MaxTiles = 64;

    /// <summary>用于覆盖视口的背景渲染器集合</summary>
    private readonly Dictionary<int, SpriteRenderer> tiles = new Dictionary<int, SpriteRenderer>();
    /// <summary>本轮布局中尚可复用的背景块索引</summary>
    private readonly List<int> unusedTileIndices = new List<int>();
    /// <summary>当前仍在管理的环境粒子</summary>
    private readonly List<ParticleInstance> particleInstances = new List<ParticleInstance>();
    /// <summary>各生成规则的下一次尝试时刻</summary>
    private float[] nextSpawnTimes;
    /// <summary>环境粒子的共同父节点</summary>
    private Transform particleRoot;
    /// <summary>天空渐变渲染器</summary>
    private SpriteRenderer skyRenderer;
    /// <summary>运行时生成的天空纹理</summary>
    private Texture2D skyTexture;
    /// <summary>引用天空纹理的运行时精灵</summary>
    private Sprite skySprite;
    /// <summary>写入渐变时复用的颜色数组</summary>
    private Color32[] skyPixels;
    /// <summary>背景模板的原始颜色</summary>
    private Color templateColor;
    /// <summary>一个背景块的世界宽度</summary>
    private float tileWidth;
    /// <summary>拼接起点的横坐标</summary>
    private float anchorX;
    /// <summary>接管背景前模板是否激活</summary>
    private bool templateWasActive;
    /// <summary>当前画质是否允许环境粒子</summary>
    private bool particlesEnabled = true;
    /// <summary>是否进入过启动流程</summary>
    private bool started;
    /// <summary>背景资源是否准备就绪</summary>
    private bool ready;
    /// <summary>当前帧使用的色板</summary>
    private SkyPalette currentPalette;
    /// <summary>过渡起始色板</summary>
    private SkyPalette fromPalette;
    /// <summary>过渡目标色板</summary>
    private SkyPalette toPalette;
    /// <summary>色板切换总秒数</summary>
    private float transitionDuration;
    /// <summary>色板过渡已用秒数</summary>
    private float transitionElapsed;

    /// <summary>
    /// 环境粒子记录
    /// - 关联对象、生成规则和最晚回收时刻
    /// </summary>
    private struct ParticleInstance
    {
        /// <summary>当前粒子对象</summary>
        public GameObject gameObject;
        /// <summary>对应的生成规则下标</summary>
        public int ruleIndex;
        /// <summary>粒子的到期时刻</summary>
        public float expiresAt;
    }

    #endregion

    #region 生命周期

    /// <summary>在场景控制器完成相机配置后创建天空及首批背景块</summary>
    private void Start()
    {
        started = true;
        Initialize();
    }

    /// <summary>组件重新启用时重建运行时资源</summary>
    private void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += HandleCameraRendering;
        if (started) Initialize();
    }

    /// <summary>在 URP 真正绘制相机前校准天空和背景块，避免相机动画产生一帧空白</summary>
    /// <param name="context">当前渲染管线上下文</param>
    /// <param name="camera">即将渲染的相机</param>
    private void HandleCameraRendering(ScriptableRenderContext context, Camera camera)
    {
        if (!ready || camera != viewCamera) return;
        RefreshTiles();
        PositionSky();
    }

    /// <summary>随目标更新背景覆盖范围、天空着色和环境粒子</summary>
    private void Update()
    {
        if (!ready) return;

        if (viewCamera == null)
        {
            RefreshTiles();
            PositionSky();
        }
        if (transitionDuration > 0f)
        {
            transitionElapsed = Mathf.Min(transitionElapsed + Time.deltaTime, transitionDuration);
            float blend = Mathf.SmoothStep(0f, 1f, transitionElapsed / transitionDuration);
            currentPalette = Blend(fromPalette, toPalette, blend);
            ApplyPalette();
            if (transitionElapsed >= transitionDuration) transitionDuration = 0f;
        }
        RefreshParticles();
    }

    /// <summary>归还粒子并销毁运行时生成的背景块和天空纹理</summary>
    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= HandleCameraRendering;
        if (!ready) return;
        ready = false;
        foreach (SpriteRenderer tile in tiles.Values)
            if (tile != null) DestroyRuntimeObject(tile.gameObject);
        tiles.Clear();

        ReleaseAllParticles();
        if (particleRoot != null) DestroyRuntimeObject(particleRoot.gameObject);
        if (skyRenderer != null) DestroyRuntimeObject(skyRenderer.gameObject);
        if (skySprite != null) DestroyRuntimeObject(skySprite);
        if (skyTexture != null) DestroyRuntimeObject(skyTexture);
        skyRenderer = null;
        skySprite = null;
        skyTexture = null;
        particleRoot = null;
        if (backgroundTemplate != null) backgroundTemplate.gameObject.SetActive(templateWasActive);
    }

    #endregion

    #region 对外控制

    /// <summary>设置需要背景覆盖的目标及其视野相机</summary>
    /// <param name="target">需要背景跟随的目标；为空时使用相机</param>
    /// <param name="camera">负责显示背景的正交相机</param>
    public void SetTarget(Transform target, Camera camera)
    {
        followTarget = target;
        viewCamera = camera;
        if (!ready) return;
        RefreshTiles();
        PositionSky();
    }

    /// <summary>控制环境粒子是否生成；关闭时归还已有实例</summary>
    /// <param name="enabledForMap">是否允许当前地图生成环境粒子</param>
    public void SetParticlesEnabled(bool enabledForMap)
    {
        particlesEnabled = enabledForMap;
        if (!particlesEnabled) ReleaseAllParticles();
    }

    /// <summary>切换正午、黄昏或半夜的天空与背景着色</summary>
    /// <param name="time">目标时段</param>
    /// <param name="seconds">过渡秒数；0 表示立即切换</param>
    public void SetTimeOfDay(MapTimeOfDay time, float seconds = 1f)
    {
        initialTime = time;
        toPalette = GetPalette(time);
        if (seconds <= 0f || !ready)
        {
            currentPalette = toPalette;
            transitionDuration = 0f;
            if (ready) ApplyPalette();
            return;
        }

        fromPalette = currentPalette;
        transitionDuration = seconds;
        transitionElapsed = 0f;
    }

    #endregion

    #region 背景拼接

    /// <summary>读取模板并初始化背景块、天空和粒子计时器</summary>
    private void Initialize()
    {
        if (ready) return;
        if (backgroundTemplate == null || backgroundTemplate.sprite == null)
        {
            Debug.LogError("背景控制器缺少背景精灵模板。", this);
            enabled = false;
            return;
        }

        if (viewCamera == null) viewCamera = Camera.main;
        if (followTarget == null && viewCamera != null) followTarget = viewCamera.transform;
        tileWidth = backgroundTemplate.bounds.size.x;
        if (tileWidth <= 0.001f)
        {
            Debug.LogError("背景精灵的世界宽度无效。", this);
            enabled = false;
            return;
        }

        anchorX = backgroundTemplate.bounds.center.x;
        templateColor = backgroundTemplate.color;
        templateWasActive = backgroundTemplate.gameObject.activeSelf;
        backgroundTemplate.gameObject.SetActive(false);
        nextSpawnTimes = new float[particles == null ? 0 : particles.Length];
        var root = new GameObject("AmbientParticles");
        root.transform.SetParent(transform, false);
        particleRoot = root.transform;
        CreateSky();
        currentPalette = GetPalette(initialTime);
        ready = true;
        ApplyPalette();
        RefreshTiles();
        PositionSky();
    }

    /// <summary>复用三块全景，按像素取整共同偏移量，避免各自取整时出现一列缝隙。</summary>
    private void RefreshPanorama()
    {
        Vector3 cameraPosition = viewCamera.transform.position;
        Vector2 size = backgroundTemplate.sprite.rect.size;
        float height = viewCamera.orthographicSize * 2;
        float worldPixel = height / Mathf.Max(1, viewCamera.pixelHeight);
        float width = Mathf.Ceil(height * size.x / size.y / worldPixel) * worldPixel;
        float phase = Mathf.Repeat((cameraPosition.x - anchorX) * parallax / tileWidth + .5f, 1) - .5f;
        float offset = Mathf.Round(phase * width / worldPixel) * worldPixel;
        float scale = width / backgroundTemplate.sprite.bounds.size.x;
        var parent = transform.lossyScale;
        for (int k = -1; k <= 1; k++)
        {
            if (!tiles.TryGetValue(k, out var tile))
            {
                tile = Instantiate(backgroundTemplate, transform);
                tile.name = "Panorama_" + k;
                tile.drawMode = SpriteDrawMode.Simple;
                tile.color = Multiply(templateColor, currentPalette.backgroundTint);
                tile.gameObject.SetActive(true);
                tiles.Add(k, tile);
            }
            tile.transform.localScale = new Vector3(scale / parent.x, scale / parent.y, 1);
            tile.transform.position = new Vector3(cameraPosition.x + k * width - offset,
                cameraPosition.y, backgroundTemplate.transform.position.z);
        }
    }

    /// <summary>只保留与目标视野相交及预加载范围内的背景块</summary>
    private void RefreshTiles()
    {
        if (fitPanorama && viewCamera && viewCamera.orthographic)
        {
            RefreshPanorama();
            return;
        }
        float centerX = followTarget != null ? followTarget.position.x : transform.position.x;
        float halfWidth = viewCamera != null && viewCamera.orthographic
            ? viewCamera.orthographicSize * viewCamera.aspect : fallbackHalfWidth;
        float margin = preloadTiles * tileWidth;
        int first = Mathf.CeilToInt((centerX - halfWidth - margin - anchorX - tileWidth * 0.5f) / tileWidth);
        int last = Mathf.FloorToInt((centerX + halfWidth + margin - anchorX + tileWidth * 0.5f) / tileWidth);
        if (last - first + 1 > MaxTiles)
        {
            Debug.LogError("背景图像过窄或视野过宽，已停止生成以避免创建过多对象。", this);
            return;
        }

        for (int index = first; index <= last; index++)
        {
            if (tiles.ContainsKey(index)) continue;
            GameObject copy = Instantiate(backgroundTemplate.gameObject, transform, true);
            copy.name = "BackgroundTile_" + index;
            copy.transform.position = backgroundTemplate.transform.position + Vector3.right * (index * tileWidth);
            copy.SetActive(true);
            SpriteRenderer renderer = copy.GetComponent<SpriteRenderer>();
            renderer.color = Multiply(templateColor, currentPalette.backgroundTint);
            tiles.Add(index, renderer);
        }

        unusedTileIndices.Clear();
        foreach (int index in tiles.Keys)
            if (index < first || index > last) unusedTileIndices.Add(index);
        foreach (int index in unusedTileIndices)
        {
            if (tiles[index] != null) DestroyRuntimeObject(tiles[index].gameObject);
            tiles.Remove(index);
        }
    }

    #endregion

    #region 天空与时段

    /// <summary>创建由运行时纹理和精灵组成的垂直渐变天空</summary>
    private void CreateSky()
    {
        skyTexture = new Texture2D(2, SkyHeight, TextureFormat.RGBA32, false);
        skyTexture.name = "SkyGradientRuntime";
        // 像素项目的渐变也需要保持整像素边界，避免相机移动时出现半透明采样边缘。
        skyTexture.filterMode = FilterMode.Point;
        skyTexture.wrapMode = TextureWrapMode.Clamp;
        skyPixels = new Color32[2 * SkyHeight];
        skySprite = Sprite.Create(skyTexture, new Rect(0, 0, 2, SkyHeight), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
        var skyObject = new GameObject("SkyGradient");
        skyObject.transform.SetParent(transform, false);
        skyRenderer = skyObject.AddComponent<SpriteRenderer>();
        skyRenderer.sprite = skySprite;
        skyRenderer.sortingLayerID = backgroundTemplate.sortingLayerID;
        skyRenderer.sortingOrder = backgroundTemplate.sortingOrder - 1;
        if (skyUnlitMaterial != null) skyRenderer.sharedMaterial = skyUnlitMaterial;
    }

    /// <summary>让天空精灵覆盖相机视野并跟随相机移动</summary>
    private void PositionSky()
    {
        if (skyRenderer == null) return;
        float halfHeight = viewCamera != null && viewCamera.orthographic ? viewCamera.orthographicSize : fallbackHalfWidth;
        float halfWidth = viewCamera != null && viewCamera.orthographic
            ? halfHeight * viewCamera.aspect : fallbackHalfWidth;
        Vector3 center = viewCamera != null ? viewCamera.transform.position
            : followTarget != null ? followTarget.position : transform.position;
        skyRenderer.transform.position = new Vector3(center.x, center.y, backgroundTemplate.transform.position.z);
        float parentScaleX = Mathf.Max(Mathf.Abs(transform.lossyScale.x), 0.0001f);
        float parentScaleY = Mathf.Max(Mathf.Abs(transform.lossyScale.y), 0.0001f);
        skyRenderer.transform.localScale = new Vector3((halfWidth * 2f + 2f) / (2f * parentScaleX),
            (halfHeight * 2f + 2f) / (SkyHeight * parentScaleY), 1f);
    }

    /// <summary>读取指定时段的 Inspector 配色</summary>
    /// <param name="time">目标时段</param>
    /// <returns>对应的天空与背景配色</returns>
    private SkyPalette GetPalette(MapTimeOfDay time)
    {
        switch (time)
        {
            case MapTimeOfDay.Sunset: return sunset;
            case MapTimeOfDay.Midnight: return midnight;
            default: return noon;
        }
    }

    /// <summary>混合两套配色以实现时段渐变</summary>
    /// <param name="from">当前配色</param>
    /// <param name="to">目标配色</param>
    /// <param name="blend">0 到 1 的混合量</param>
    /// <returns>混合后的配色</returns>
    private static SkyPalette Blend(SkyPalette from, SkyPalette to, float blend)
    {
        return new SkyPalette
        {
            top = Color.Lerp(from.top, to.top, blend),
            horizon = Color.Lerp(from.horizon, to.horizon, blend),
            backgroundTint = Color.Lerp(from.backgroundTint, to.backgroundTint, blend)
        };
    }

    /// <summary>把时段配色写入天空精灵及全部背景块</summary>
    private void ApplyPalette()
    {
        if (skyTexture != null)
        {
            for (int y = 0; y < SkyHeight; y++)
            {
                Color32 pixel = Color.Lerp(currentPalette.horizon, currentPalette.top, y / (float)(SkyHeight - 1));
                skyPixels[y * 2] = pixel;
                skyPixels[y * 2 + 1] = pixel;
            }
            skyTexture.SetPixels32(skyPixels);
            skyTexture.Apply(false, false);
        }

        Color tint = Multiply(templateColor, currentPalette.backgroundTint);
        foreach (SpriteRenderer tile in tiles.Values)
            if (tile != null) tile.color = tint;
    }

    /// <summary>相乘时保留背景模板自身的透明度</summary>
    /// <param name="source">模板颜色</param>
    /// <param name="tint">时段着色</param>
    /// <returns>组合后的精灵颜色</returns>
    private static Color Multiply(Color source, Color tint)
    {
        return new Color(source.r * tint.r, source.g * tint.g, source.b * tint.b, source.a);
    }

    #endregion

    #region 环境粒子

    /// <summary>按每种规则分别生成并回收粒子，支持多个粒子或云朵预制体</summary>
    private void RefreshParticles()
    {
        if (!particlesEnabled) return;
        float now = Time.time;
        Vector3 center = followTarget != null ? followTarget.position : transform.position;
        for (int i = particleInstances.Count - 1; i >= 0; i--)
        {
            ParticleInstance instance = particleInstances[i];
            GameObject particle = instance.gameObject;
            if (particle == null || !particle.activeInHierarchy)
            {
                particleInstances.RemoveAt(i);
                continue;
            }

            Vector3 delta = particle.transform.position - center;
            if ((instance.expiresAt > 0f && now >= instance.expiresAt)
                || Mathf.Abs(delta.x) > particleCullDistance || Mathf.Abs(delta.y) > particleCullDistance)
            {
                if (!ObjectPoolManager.TryRelease(particle)) DestroyRuntimeObject(particle);
                particleInstances.RemoveAt(i);
            }
        }

        for (int i = 0; i < nextSpawnTimes.Length; i++)
        {
            ParticleRule rule = particles[i];
            if (rule == null || rule.prefab == null || rule.maxAlive <= 0 || now < nextSpawnTimes[i]) continue;
            int alive = 0;
            foreach (ParticleInstance instance in particleInstances)
                if (instance.ruleIndex == i) alive++;
            if (alive < rule.maxAlive)
            {
                float x = UnityEngine.Random.Range(rule.horizontalRange.x, rule.horizontalRange.y);
                float y = UnityEngine.Random.Range(rule.verticalRange.x, rule.verticalRange.y);
                Vector3 position = center + new Vector3(x, y, 0f);
                GameObject particle = ObjectPoolManager.GetOrCreate().Spawn(rule.prefab, position, Quaternion.identity, particleRoot);
                if (particle != null)
                    particleInstances.Add(new ParticleInstance
                    {
                        gameObject = particle,
                        ruleIndex = i,
                        expiresAt = rule.lifetime > 0f ? now + rule.lifetime : 0f
                    });
            }
            nextSpawnTimes[i] = now + Mathf.Max(0.1f, rule.spawnInterval);
        }
    }

    /// <summary>把当前地图生成的粒子全部归还对象池</summary>
    private void ReleaseAllParticles()
    {
        foreach (ParticleInstance instance in particleInstances)
            if (instance.gameObject != null && !ObjectPoolManager.TryRelease(instance.gameObject))
                DestroyRuntimeObject(instance.gameObject);
        particleInstances.Clear();
    }

    #endregion

    #region 资源释放

    /// <summary>运行时延迟销毁，编辑器预览时立即销毁</summary>
    /// <param name="value">待释放的 Unity 对象</param>
    private static void DestroyRuntimeObject(UnityEngine.Object value)
    {
        if (value == null) return;
        if (Application.isPlaying) Destroy(value);
        else DestroyImmediate(value);
    }

    #endregion
}
