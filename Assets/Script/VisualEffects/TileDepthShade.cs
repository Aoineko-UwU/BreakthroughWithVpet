using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// 地形深度阴影
/// - 合并多个 Tilemap 的占用区域生成深度贴图，让地形亮度在格内连续过渡。
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Tilemap))]
public sealed class TileDepthShade : MonoBehaviour
{
    #region 阴影配置

    [Tooltip("从暴露地块到最暗地块之间的格数。")]
    [SerializeField, Min(1)] private int fadeDepth = 7;

    [Tooltip("最深处的颜色倍率；白色表示不变暗。")]
    [SerializeField] private Color deepColor = new Color(0.48f, 0.49f, 0.55f, 1f);

    [Tooltip("像素化混合强度。0 为完全平滑，1 为半格像素块；建议 0.35～0.45。")]
    [SerializeField, Range(0f, 1f)] private float pixelBlend = 0.4f;

    [Tooltip("安全限制：超大地图不会在启动时分配超过此数量的计算格。")]
    [SerializeField, Min(1024)] private int maxCalculationCells = 1000000;

    [Tooltip("使用深度贴图的 URP 2D 地形材质。只分配给需要深度阴影的 Tilemap。")]
    [SerializeField] private Material depthMaterial;

    [Tooltip("与当前地形合并计算并共用阴影的其他 Tilemap，例如 Water。需与当前 Grid 同朝向，允许半格位置偏移。")]
    [SerializeField] private Tilemap[] additionalTilemaps;

    /// <summary>每个地块的世界坐标采样次数；半格采样可准确兼容水层的半格偏移。</summary>
    private const int SamplesPerCell = 2;

    #endregion

    #region 运行状态

    /// <summary>旧地形的主图层</summary>
    private Tilemap ground;
    /// <summary>需要在禁用时恢复的渲染器状态</summary>
    private readonly List<RendererState> rendererStates = new List<RendererState>();
    /// <summary>根据地形占用生成的深度图</summary>
    private Texture2D shadeTexture;

    /// <summary>
    /// 地形渲染器快照
    /// - 保存接管渲染前的材质和属性块
    /// </summary>
    private struct RendererState
    {
        /// <summary>参与着色的渲染器</summary>
        public TilemapRenderer renderer;
        /// <summary>原始共享材质</summary>
        public Material material;
        /// <summary>接管前的属性块</summary>
        public MaterialPropertyBlock properties;
    }

    /// <summary>深度贴图属性编号</summary>
    private static readonly int ShadeTexId = Shader.PropertyToID("_ShadeTex");
    /// <summary>世界投影范围属性编号</summary>
    private static readonly int ShadeRectId = Shader.PropertyToID("_ShadeRect");
    /// <summary>深部色调属性编号</summary>
    private static readonly int DeepColorId = Shader.PropertyToID("_DeepColor");
    /// <summary>采样网格属性编号</summary>
    private static readonly int ShadeGridId = Shader.PropertyToID("_ShadeGrid");
    /// <summary>像素化混合强度属性编号</summary>
    private static readonly int PixelBlendId = Shader.PropertyToID("_PixelBlend");

    #endregion

    #region 生命周期

    /// <summary>运行时建立阴影；编辑预制体时不修改其 Tile 数据。</summary>
    private void OnEnable()
    {
        if (Application.isPlaying) RefreshShading();
    }

    /// <summary>关闭效果时恢复原材质并释放运行时贴图。</summary>
    private void OnDisable()
    {
        RestoreRenderers();
    }

    #endregion

    #region 阴影计算

    /// <summary>
    /// 重新计算当前地形及附加 Tilemap 共用的深度阴影。
    /// <br></br>运行时改变地块后可主动调用此方法；不会修改 Tile 资源或逐格颜色。
    /// </summary>
    public void RefreshShading()
    {
        if (ground == null) ground = GetComponent<Tilemap>();
        if (depthMaterial == null)
        {
            Debug.LogWarning("地形深度阴影缺少深度材质。", this);
            return;
        }

        List<Tilemap> maps = new List<Tilemap> { ground };
        if (additionalTilemaps != null)
        {
            foreach (Tilemap map in additionalTilemaps)
            {
                if (map != null && !maps.Contains(map)) maps.Add(map);
            }
        }

        Vector3 cellOrigin = ground.CellToWorld(Vector3Int.zero);
        float cellWidth = Mathf.Abs(ground.CellToWorld(Vector3Int.right).x - cellOrigin.x);
        float cellHeight = Mathf.Abs(ground.CellToWorld(Vector3Int.up).y - cellOrigin.y);
        if (cellWidth < 0.0001f || cellHeight < 0.0001f)
        {
            Debug.LogWarning("地形深度阴影需要未旋转且尺寸非零的正交 Grid。", this);
            return;
        }

        float stepX = cellWidth / SamplesPerCell;
        float stepY = cellHeight / SamplesPerCell;
        float minWorldX = float.PositiveInfinity;
        float minWorldY = float.PositiveInfinity;
        float maxWorldX = float.NegativeInfinity;
        float maxWorldY = float.NegativeInfinity;
        foreach (Tilemap map in maps)
        {
            BoundsInt bounds = map.cellBounds;
            if (bounds.size.x <= 0 || bounds.size.y <= 0 || bounds.size.z != 1) continue;
            Vector3 first = map.CellToWorld(bounds.min);
            Vector3 last = map.CellToWorld(bounds.max);
            minWorldX = Mathf.Min(minWorldX, first.x, last.x);
            minWorldY = Mathf.Min(minWorldY, first.y, last.y);
            maxWorldX = Mathf.Max(maxWorldX, first.x, last.x);
            maxWorldY = Mathf.Max(maxWorldY, first.y, last.y);
        }
        if (float.IsInfinity(minWorldX)) return;

        float minXInSamples = minWorldX / stepX;
        float minYInSamples = minWorldY / stepY;
        minWorldX = (Mathf.Abs(minXInSamples - Mathf.Round(minXInSamples)) < 0.0001f
            ? Mathf.Round(minXInSamples) : Mathf.Floor(minXInSamples)) * stepX;
        minWorldY = (Mathf.Abs(minYInSamples - Mathf.Round(minYInSamples)) < 0.0001f
            ? Mathf.Round(minYInSamples) : Mathf.Floor(minYInSamples)) * stepY;
        int textureWidth = Mathf.CeilToInt((maxWorldX - minWorldX) / stepX - 0.0001f);
        int textureHeight = Mathf.CeilToInt((maxWorldY - minWorldY) / stepY - 0.0001f);
        int width = textureWidth + 2;
        int height = textureHeight + 1;
        long cellCount = (long)width * height;
        if (textureWidth <= 0 || textureHeight <= 0 || cellCount > maxCalculationCells)
        {
            Debug.LogWarning("地形阴影计算范围超过安全限制或为空。", this);
            return;
        }

        // 半格世界坐标采样将 Ground 与 Water 合并；左右和顶部再留一圈外部空气。
        bool[] solid = new bool[(int)cellCount];
        bool[] outdoorAir = new bool[(int)cellCount];
        int[] depth = new int[(int)cellCount];
        for (int i = 0; i < depth.Length; i++) depth[i] = -1;

        for (int y = 0; y < textureHeight; y++)
        {
            for (int x = 0; x < textureWidth; x++)
            {
                Vector3 world = new Vector3(minWorldX + (x + 0.5f) * stepX, minWorldY + (y + 0.5f) * stepY, 0f);
                foreach (Tilemap map in maps)
                {
                    world.z = map.transform.position.z;
                    if (!map.HasTile(map.WorldToCell(world))) continue;
                    solid[y * width + x + 1] = true;
                    break;
                }
            }
        }

        Queue<int> airQueue = new Queue<int>();
        for (int x = 0; x < width; x++) EnqueueAir((height - 1) * width + x, solid, outdoorAir, airQueue);
        for (int y = 0; y < height; y++)
        {
            EnqueueAir(y * width, solid, outdoorAir, airQueue);
            EnqueueAir(y * width + width - 1, solid, outdoorAir, airQueue);
        }

        while (airQueue.Count > 0)
        {
            int index = airQueue.Dequeue();
            int x = index % width;
            int y = index / width;
            if (x > 0) EnqueueAir(index - 1, solid, outdoorAir, airQueue);
            if (x + 1 < width) EnqueueAir(index + 1, solid, outdoorAir, airQueue);
            if (y > 0) EnqueueAir(index - width, solid, outdoorAir, airQueue);
            if (y + 1 < height) EnqueueAir(index + width, solid, outdoorAir, airQueue);
        }

        Queue<int> groundQueue = new Queue<int>();
        for (int y = 0; y < textureHeight; y++)
        {
            for (int x = 1; x < width - 1; x++)
            {
                int index = y * width + x;
                if (!solid[index]) continue;
                if (outdoorAir[index - 1] || outdoorAir[index + 1] ||
                    (y > 0 && outdoorAir[index - width]) || outdoorAir[index + width])
                {
                    depth[index] = 0;
                    groundQueue.Enqueue(index);
                }
            }
        }

        while (groundQueue.Count > 0)
        {
            int index = groundQueue.Dequeue();
            int x = index % width;
            int y = index / width;
            int nextDepth = depth[index] + 1;
            if (x > 0) EnqueueGround(index - 1, nextDepth, solid, depth, groundQueue);
            if (x + 1 < width) EnqueueGround(index + 1, nextDepth, solid, depth, groundQueue);
            if (y > 0) EnqueueGround(index - width, nextDepth, solid, depth, groundQueue);
            if (y + 1 < height) EnqueueGround(index + width, nextDepth, solid, depth, groundQueue);
        }

        // 一个纹素对应一个地块中心；材质的双线性采样负责格内与跨格的平滑过渡。
        Texture2D nextTexture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false, true);
        nextTexture.name = name + "_DepthShade";
        nextTexture.filterMode = FilterMode.Bilinear;
        nextTexture.wrapMode = TextureWrapMode.Clamp;
        Color32[] pixels = new Color32[textureWidth * textureHeight];
        for (int y = 0; y < textureHeight; y++)
        {
            for (int x = 0; x < textureWidth; x++)
            {
                int index = y * width + x + 1;
                float amount = !solid[index] ? 0f : depth[index] < 0 ? 1f : Mathf.Clamp01((float)depth[index] / (fadeDepth * SamplesPerCell));
                amount = Mathf.SmoothStep(0f, 1f, amount);
                byte value = (byte)Mathf.RoundToInt(amount * 255f);
                pixels[y * textureWidth + x] = new Color32(value, 0, 0, 255);
            }
        }
        nextTexture.SetPixels32(pixels);
        nextTexture.Apply(false, true);

        // 同一张贴图按世界坐标投射到所有渲染层，水土交界不会因 Tilemap 分离而断开。
        RestoreRenderers();
        Vector4 shadeRect = new Vector4(minWorldX, minWorldY, 1f / (textureWidth * stepX), 1f / (textureHeight * stepY));
        foreach (Tilemap map in maps)
        {
            TilemapRenderer renderer = map.GetComponent<TilemapRenderer>();
            if (renderer == null) continue;
            MaterialPropertyBlock original = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(original);
            rendererStates.Add(new RendererState { renderer = renderer, material = renderer.sharedMaterial, properties = original });
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(properties);
            properties.SetTexture(ShadeTexId, nextTexture);
            properties.SetVector(ShadeRectId, shadeRect);
            properties.SetColor(DeepColorId, deepColor);
            properties.SetVector(ShadeGridId, new Vector4(textureWidth, textureHeight, 1f / textureWidth, 1f / textureHeight));
            properties.SetFloat(PixelBlendId, pixelBlend);
            renderer.sharedMaterial = depthMaterial;
            renderer.SetPropertyBlock(properties);
        }
        shadeTexture = nextTexture;
    }

    /// <summary>将与外界连通的空格加入广度搜索队列。</summary>
    /// <param name="index">待检查的线性格子索引。</param>
    /// <param name="solid">地块占用表。</param>
    /// <param name="visited">已发现的外部空气表。</param>
    /// <param name="queue">空气搜索队列。</param>
    private static void EnqueueAir(int index, bool[] solid, bool[] visited, Queue<int> queue)
    {
        if (solid[index] || visited[index]) return;
        visited[index] = true;
        queue.Enqueue(index);
    }

    /// <summary>继续向地形内部传播深度。</summary>
    /// <param name="index">待检查的线性格子索引。</param>
    /// <param name="nextDepth">该地块距亮面的格数。</param>
    /// <param name="solid">地块占用表。</param>
    /// <param name="depth">已计算的深度表。</param>
    /// <param name="queue">地形搜索队列。</param>
    private static void EnqueueGround(int index, int nextDepth, bool[] solid, int[] depth, Queue<int> queue)
    {
        if (!solid[index] || depth[index] >= 0) return;
        depth[index] = nextDepth;
        queue.Enqueue(index);
    }

    /// <summary>恢复所有渲染器原状态；各 Tilemap 的颜色与标志始终保持不变。</summary>
    private void RestoreRenderers()
    {
        foreach (RendererState state in rendererStates)
        {
            if (state.renderer == null) continue;
            state.renderer.sharedMaterial = state.material;
            state.renderer.SetPropertyBlock(state.properties);
        }
        rendererStates.Clear();
        DestroyTexture(shadeTexture);
        shadeTexture = null;
    }

    /// <summary>按编辑器或运行时的生命周期释放生成的纹理。</summary>
    /// <param name="texture">需要释放的运行时纹理。</param>
    private static void DestroyTexture(Texture texture)
    {
        if (texture == null) return;
        if (Application.isPlaying) Destroy(texture);
        else DestroyImmediate(texture);
    }

    #endregion
}
