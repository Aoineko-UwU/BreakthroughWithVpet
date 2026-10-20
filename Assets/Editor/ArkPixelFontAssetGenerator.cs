using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// 方舟像素字体资源生成工具
/// - 在编辑器内按项目字符清单生成 TMP SDF 图集，并以 zpix 补足缺字。
/// </summary>
internal static class ArkPixelFontAssetGenerator
{
    private const string SourcePath = "Assets/Font/SourceFonts/ark-pixel-12px-proportional-zh_hans.ttf";
    private const string CharacterPath = "Assets/Font/GameCharacters.txt";
    private const string FallbackPath = "Assets/Font/TMP/Resources/Fonts & Materials/zpix.asset";
    private const string AssetPath = "Assets/Font/TMP/Resources/Fonts & Materials/Ark Pixel 12 SDF.asset";

    /// <summary>
    /// 生成可复用的 Ark Pixel TMP 字体资产，并预置游戏已使用的字符。
    /// </summary>
    [MenuItem("Tools/BreakthroughWithVpet/Generate Ark Pixel TMP")]
    private static void Generate()
    {
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetPath) != null)
        {
            UnityEngine.Debug.LogWarning("Ark Pixel TMP 字体资产已存在，本工具不会覆盖现有资产。");
            return;
        }

        AssetDatabase.ImportAsset(SourcePath, ImportAssetOptions.ForceUpdate);
        Font source = AssetDatabase.LoadAssetAtPath<Font>(SourcePath);
        TMP_FontAsset fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackPath);
        Shader sdfShader = Shader.Find("TextMeshPro/Distance Field");
        if (source == null || fallback == null || sdfShader == null)
        {
            UnityEngine.Debug.LogError("Ark Pixel 字体、zpix 回退字体或 TMP SDF Shader 未就绪，生成已中止。");
            return;
        }

        string characterFile = Path.Combine(Application.dataPath, "Font/GameCharacters.txt");
        if (!File.Exists(characterFile))
        {
            UnityEngine.Debug.LogError("未找到字符清单：" + CharacterPath);
            return;
        }

        uint[] characters = CollectCharacters(File.ReadAllText(characterFile));
        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
            source, 74, 5, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, false);
        if (fontAsset == null)
        {
            UnityEngine.Debug.LogError("Ark Pixel TMP 字体资产生成失败，请检查源字体导入设置。");
            return;
        }

        fontAsset.name = "Ark Pixel 12 SDF";
        fontAsset.material.shader = sdfShader;
        fontAsset.material.name = "Ark Pixel 12 SDF Material";
        Texture2D atlas = fontAsset.atlasTextures[0];
        atlas.name = "Ark Pixel 12 SDF Atlas";

        AssetDatabase.CreateAsset(fontAsset, AssetPath);
        AssetDatabase.AddObjectToAsset(atlas, fontAsset);
        AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);

        fontAsset.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
        fontAsset.TryAddCharacters(characters, out uint[] missing);

        uint[] unexpectedMissing = missing == null
            ? Array.Empty<uint>()
            : missing.Where(codepoint => codepoint != 0x8389).ToArray();
        if (unexpectedMissing.Length > 0)
        {
            UnityEngine.Debug.LogError("Ark Pixel 字体生成后仍缺少未预期字符：" +
                string.Join(", ", unexpectedMissing.Select(codepoint => "U+" + codepoint.ToString("X4"))));
        }

        EditorUtility.SetDirty(fontAsset);
        EditorUtility.SetDirty(fontAsset.material);
        EditorUtility.SetDirty(atlas);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        UnityEngine.Debug.Log("Ark Pixel TMP 生成完成；图集字符数：" + fontAsset.characterTable.Count +
            "，缺字由 zpix 回退：" + (missing == null ? 0 : missing.Length) + "。", fontAsset);
    }

    /// <summary>
    /// 从字符清单收集唯一 Unicode 码点，并保留文字排版所需的空格。
    /// </summary>
    /// <param name="content">UTF-8 编码的游戏字符清单。</param>
    /// <returns>去重并排序后的 Unicode 码点。</returns>
    private static uint[] CollectCharacters(string content)
    {
        var characters = new HashSet<uint>();
        for (int i = 0; i < content.Length; i++)
        {
            char current = content[i];
            if (char.IsHighSurrogate(current) && i + 1 < content.Length && char.IsLowSurrogate(content[i + 1]))
            {
                characters.Add((uint)char.ConvertToUtf32(current, content[++i]));
            }
            else if (current == ' ' || !char.IsWhiteSpace(current))
            {
                characters.Add(current);
            }
        }

        return characters.OrderBy(codepoint => codepoint).ToArray();
    }
}
