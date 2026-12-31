using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

#region 动画烘焙与预制体同步

/// <summary>
/// 营地资源编辑工具
/// - 在编辑器中烘焙加载动作并同步预制体文案
/// </summary>
public static class CampAssetTools
{
    /// <summary>仅清理当前项目的游戏进度，保留音量、窗口和画质</summary>
    [MenuItem("Tools/暮色营地/清理存档", false, 200)]
    private static void ClearProgress()
    {
        GameProgress.SelectAccount(GameProgress.Current.Account);
        GameProgress.Current.Clear();
        Debug.Log("已清理当前存档位，其他存档与设置保留");
    }

    /// <summary>清空当前账号三个存档位，保留画面和声音设置</summary>
    [MenuItem("Tools/暮色营地/清理当前账号全部三档", false, 202)]
    private static void ClearAllSlots()
    {
        GameProgress.ClearAllSlots();
        Debug.Log("已清理当前账号的三个存档位，设置保留");
    }

    /// <summary>避免运行中停留的状态重新写回存档</summary>
    /// <returns>编辑器处于编辑模式时允许清理</returns>
    [MenuItem("Tools/暮色营地/清理存档", true)]
    [MenuItem("Tools/暮色营地/清理当前账号全部三档", true)]
    private static bool CanClearProgress() => !EditorApplication.isPlayingOrWillChangePlaymode;

    /// <summary>图集中每帧的边长，单位为像素</summary>
    private const int Cell = 248;
    /// <summary>角色原画布的世界宽度，身体、食物和前景手势共用同一坐标系</summary>
    private const float ActorSize = 10f;
    /// <summary>加载图集输出目录</summary>
    private const string Art = "Assets/Textures/UI/Loading";
    /// <summary>加载动作配置输出目录</summary>
    private const string Poses = "Assets/Resources/Loading";
    /// <summary>按动作索引排列的源动画路径</summary>
    private static readonly string[] Sources =
    {
        "dance/dancing", "eat/eat", "fall/02_falling", "sleep/03_sleeping", "walk/01_walking", "idle/idle01"
    };

    /// <summary>提取动作关键帧并写入图集和时间表</summary>
    [MenuItem("Tools/暮色营地/重建加载动画")]
    public static void Bake()
    {
        Directory.CreateDirectory(Art);
        Directory.CreateDirectory(Poses);
        AssetDatabase.Refresh();
        for (int i = 0; i < Sources.Length; ++i)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Animation/Vpet/" + Sources[i] + ".anim");
            var binding = AnimationUtility.GetObjectReferenceCurveBindings(clip)
                .First(b => b.type == typeof(SpriteRenderer) && b.path == "");
            var keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
            var frames = keys.Select(k => (Sprite)k.value).Distinct().ToArray();
            var sprites = BakeAtlas(clip.name, frames);
            string path = Poses + "/" + i + ".asset";
            var pose = AssetDatabase.LoadAssetAtPath<LoadingPose>(path);
            if (!pose)
            {
                pose = ScriptableObject.CreateInstance<LoadingPose>();
                AssetDatabase.CreateAsset(pose, path);
            }
            pose.duration = clip.length;
            pose.frames = keys.Select(k => sprites[System.Array.IndexOf(frames, (Sprite)k.value)]).ToArray();
            pose.times = keys.Select(k => k.time).ToArray();
            pose.meal = BakeMeal(clip, keys);
            EditorUtility.SetDirty(pose);
            AssetDatabase.SaveAssetIfDirty(pose);
        }
    }

    /// <summary>由身体切帧时间采样手部及食物轨道，加载界面无需依赖整套场景动画。</summary>
    /// <param name="clip">当前动作的源片段。</param>
    /// <param name="body">按时间排序的主体精灵关键帧。</param>
    /// <returns>逐帧的前景数据，非进食动作返回空数组。</returns>
    private static LoadingPose.MealFrame[] BakeMeal(AnimationClip clip, ObjectReferenceKeyframe[] body)
    {
        var binding = EditorCurveBinding.PPtrCurve("hand", typeof(SpriteRenderer), "m_Sprite");
        var keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
        if (keys == null || keys.Length == 0) return System.Array.Empty<LoadingPose.MealFrame>();

        var hands = keys.Select(k => (Sprite)k.value).Where(s => s).Distinct().ToArray();
        var atlas = BakeAtlas(clip.name + "_hands", hands);
        var x = FoodCurve(clip, "m_LocalPosition.x");
        var y = FoodCurve(clip, "m_LocalPosition.y");
        var size = FoodCurve(clip, "m_LocalScale.x");
        var angle = FoodCurve(clip, "localEulerAnglesRaw.z");
        var alpha = AnimationUtility.GetEditorCurve(clip,
            EditorCurveBinding.FloatCurve("eatingItem", typeof(SpriteRenderer), "m_Color.a"));

        var result = new LoadingPose.MealFrame[body.Length];
        int grip = 0;
        for (int i = 0; i < body.Length; i++)
        {
            float time = body[i].time;
            while (grip + 1 < keys.Length && keys[grip + 1].time <= time) ++grip;
            int index = System.Array.IndexOf(hands, (Sprite)keys[grip].value);
            result[i] = new LoadingPose.MealFrame
            {
                hand = index < 0 ? null : atlas[index],
                offset = new Vector2(x.Evaluate(time), y.Evaluate(time)) / ActorSize,
                size = size.Evaluate(time) / ActorSize,
                angle = angle.Evaluate(time),
                alpha = alpha.Evaluate(time)
            };
        }
        return result;
    }

    /// <summary>读取物品子节点的动画曲线。</summary>
    /// <param name="clip">包含物品轨道的进食片段。</param>
    /// <param name="property">变换属性路径。</param>
    /// <returns>用于采样物品姿势的曲线。</returns>
    private static AnimationCurve FoodCurve(AnimationClip clip, string property) =>
        AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve("eatingItem", typeof(Transform), property));

    /// <summary>按切片轴心还原角色画布，只复制本帧范围，防止相邻精灵混入透明区</summary>
    /// <param name="source">动作图集上的身体或手部切片</param>
    /// <param name="target">单帧缩放缓冲</param>
    /// <param name="sheet">加载图集</param>
    /// <param name="x">目标格左边缘</param>
    /// <param name="y">目标格下边缘</param>
    private static void CopyActorFrame(Sprite source, RenderTexture target, Texture2D sheet, int x, int y)
    {
        var texture = source.texture;
        var size = new Vector2(texture.width, texture.height);
        float side = ActorSize * source.pixelsPerUnit;
        Vector2 origin = source.rect.min + source.pivot - Vector2.one * (side * .5f);
        Graphics.Blit(texture, target, Vector2.one * side / size, origin / size);
        RenderTexture.active = target;

        Vector2 min = (source.rect.min - origin) * (Cell / side);
        Vector2 max = (source.rect.max - origin) * (Cell / side);
        int left = Mathf.Max(0, Mathf.FloorToInt(min.x));
        int bottom = Mathf.Max(0, Mathf.FloorToInt(min.y));
        int right = Mathf.Min(Cell, Mathf.CeilToInt(max.x));
        int top = Mathf.Min(Cell, Mathf.CeilToInt(max.y));
        sheet.ReadPixels(new Rect(left, bottom, right - left, top - bottom), x + left, y + bottom, false);
    }

    /// <summary>绘制帧序列并按帧名导入切片</summary>
    /// <param name="name">图集名称</param>
    /// <param name="frames">去重后的源精灵</param>
    /// <returns>按名称排序的精灵数组</returns>
    private static Sprite[] BakeAtlas(string name, Sprite[] frames)
    {
        string path = Art + "/" + name + ".png";
        // 保持整张图集宽高为二的幂，避免生成多级纹理时退回未压缩格式。
        int columns = Mathf.NextPowerOfTwo(Mathf.CeilToInt(Mathf.Sqrt(frames.Length)));
        int rows = Mathf.NextPowerOfTwo(Mathf.CeilToInt((float)frames.Length / columns));
        // 透明边距隔开相邻帧，缩小加载界面时避免采到旁边的轮廓。
        const int padding = 4;
        const int stride = Cell + padding * 2;
        var sheet = new Texture2D(columns * stride, rows * stride, TextureFormat.RGBA32, false);
        // 裁切后只写入角色所在区域，未写入的透明边、空格和帧间距需要显式清空。
        var pixels = sheet.GetRawTextureData<Color32>();
        for (int i = 0; i < pixels.Length; i++) pixels[i] = default;
        var meta = new SpriteMetaData[frames.Length];
        var previous = RenderTexture.active;
        var target = RenderTexture.GetTemporary(Cell, Cell, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        try
        {
            for (int j = 0; j < frames.Length; j++)
            {
                int x = j % columns * stride + padding, y = j / columns * stride + padding;
                CopyActorFrame(frames[j], target, sheet, x, y);
                meta[j] = new SpriteMetaData { name = name + "_" + j.ToString("00"), rect = new Rect(x,y,Cell,Cell) };
            }
            sheet.Apply(false);
            File.WriteAllBytes(path, sheet.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.DestroyImmediate(sheet);
        }

        // 已有图集先替换切片再一起导入，避免缩小图集后按旧坐标越界切图。
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (!importer)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            importer = (TextureImporter)AssetImporter.GetAtPath(path);
        }
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = true;
        importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
        importer.mipMapBias = -.45f;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Trilinear;
#pragma warning disable CS0618
        importer.spritesheet = meta;
#pragma warning restore CS0618
        importer.SaveAndReimport();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name).ToArray();
        if (sprites.Length != frames.Length)
            throw new InvalidDataException($"加载图集 {path} 需要 {frames.Length} 帧，实际导入 {sprites.Length} 帧");
        return sprites;
    }

    /// <summary>将词典文案同步到预制体文本组件</summary>
    [MenuItem("Tools/暮色营地/同步文案到预制体")]
    public static void SyncText()
    {
        GameWords.Reset();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/UI/System", "Assets/Resources/UI" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            // 跳过无文案的资源，避免编辑器重写无关的序列化字段。
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!source.GetComponentInChildren<UiCaption>(true) && !source.GetComponent<GuideRow>() &&
                !source.GetComponent<MenuGuideWindow>() && !source.GetComponent<MenuDifficultyWindow>() &&
                !source.GetComponent<SceneTransit>()) continue;
            using var scope = new PrefabUtility.EditPrefabContentsScope(path);
            var root = scope.prefabContentsRoot;
            foreach (var caption in root.GetComponentsInChildren<UiCaption>(true))
                caption.Refresh();
            if (root.GetComponent<SceneTransit>())
            {
                root.transform.Find("SafeArea/Content/Heading").GetComponent<TMPro.TMP_Text>().text = GameWords.Get("loading");
                root.transform.Find("SafeArea/Content/TravelTip/Tip").GetComponent<TMPro.TMP_Text>().text = GameWords.Get("tip0");
            }
            if (root.GetComponent<GuideRow>() is GuideRow row)
            {
                var entries = GuideContentBuilder.LoadCatalog().pages.FirstOrDefault()?.entries;
                if (entries != null && entries.Length > 0) row.Bind(entries[0]);
            }
            if (root.GetComponent<MenuDifficultyWindow>())
            {
                var normal = AssetDatabase.LoadAssetAtPath<GameDifficultyConfig>("Assets/Script/GameFlow/DifficultyConfigs/Normal.asset");
                if (normal) root.transform.Find("SafeArea/Content/Description").GetComponent<TMPro.TMP_Text>().text =
                    MenuDifficultyWindow.FormatStats(normal);
            }
            if (root.GetComponent<MenuGuideWindow>())
            {
                var pages = GuideContentBuilder.LoadCatalog().pages;
                var scrolls = root.GetComponentsInChildren<ScrollRect>(true);
                for (int i = 0; i < Mathf.Min(scrolls.Length, pages.Length); ++i)
                {
                    GuideContentBuilder.BuildMenuPage(scrolls[i], pages[i]);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(scrolls[i].content);
                }
                root.transform.Find("SafeArea/Content/Text-Title").GetComponent<TMPro.TMP_Text>().text = pages[0].title;
            }
        }
    }
}

#endregion
