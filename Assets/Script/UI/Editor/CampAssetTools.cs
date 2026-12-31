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
        var file = GameProgress.Current;
        file.Clear();
        if (file.Account == "local")
        {
            PlayerPrefs.DeleteKey(TutorialProgress.Visit);
            PlayerPrefs.DeleteKey(TutorialProgress.Finish);
        }
        foreach (string key in new[] { "isRestart", "respawnX", "respawnY", "respawnOrder" })
            PlayerPrefs.DeleteKey(GameProgress.DeviceKey(key));
        PlayerPrefs.Save();
        Debug.Log("已清理当前账号的关卡、教学、永久饰品和重生点，保留游戏设置");
    }

    /// <summary>避免运行中停留的状态重新写回存档</summary>
    /// <returns>编辑器处于编辑模式时允许清理</returns>
    [MenuItem("Tools/暮色营地/清理存档", true)]
    private static bool CanClearProgress() => !EditorApplication.isPlayingOrWillChangePlaymode;

    /// <summary>图集中每帧的边长，单位为像素</summary>
    private const int Cell = 256;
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
            EditorUtility.SetDirty(pose);
            AssetDatabase.SaveAssetIfDirty(pose);
        }
    }

    /// <summary>绘制帧序列并按帧名导入切片</summary>
    /// <param name="name">图集名称</param>
    /// <param name="frames">去重后的源精灵</param>
    /// <returns>按名称排序的精灵数组</returns>
    private static Sprite[] BakeAtlas(string name, Sprite[] frames)
    {
        string path = Art + "/" + name + ".png";
        int columns = Mathf.CeilToInt(Mathf.Sqrt(frames.Length));
        int rows = Mathf.CeilToInt((float)frames.Length / columns);
        var sheet = new Texture2D(columns * Cell, rows * Cell, TextureFormat.RGBA32, false);
        var meta = new SpriteMetaData[frames.Length];
        var previous = RenderTexture.active;
        var target = RenderTexture.GetTemporary(Cell, Cell, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        try
        {
            for (int j = 0; j < frames.Length; j++)
            {
                int x = j % columns * Cell, y = j / columns * Cell;
                var source = frames[j];
                Vector2 size = new Vector2(source.texture.width, source.texture.height);
                Graphics.Blit(source.texture, target, source.rect.size / size, source.rect.min / size);
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0, 0, Cell, Cell), x, y, false);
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

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
#pragma warning disable CS0618
        importer.spritesheet = meta;
#pragma warning restore CS0618
        importer.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name).ToArray();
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
