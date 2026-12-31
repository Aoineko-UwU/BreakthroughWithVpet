using System;
using System.IO;
using System.Reflection;
using Febucci.UI;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// 暮色营地插件接入工具
/// - 只在安装六个本地包后复制到编辑器目录，避免未安装插件的检出版本依赖第三方程序集
/// </summary>
public static class CampPluginSetup
{
    #region 首次配置

    /// <summary>核对当前项目与活动场景，避免在其他工程或游戏运行中写入设置</summary>
    private static void CheckProject()
    {
        var path = Application.dataPath;
        var scene = SceneManager.GetActiveScene();
        Debug.Log($"插件检查 {path}，场景 {scene.path}，平台 {EditorUserBuildSettings.activeBuildTarget}");
        if (!File.Exists(Path.Combine(path, "Script/Core/GameProgress.cs")) ||
            !File.Exists(Path.Combine(path, "Settings/Rendering/VpetURP2D.asset")) ||
            EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
            !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))
            throw new InvalidOperationException("请在暮色营地工程停止播放、完成编译并核对渲染管线后再操作");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("请先处理场景里的未保存改动");
    }

    /// <summary>首次生成特效库和 URP 材质，只调整插件本身的设置</summary>
    [MenuItem("Tools/暮色营地/插件/初始化六个插件", false, 301)]
    public static void Configure()
    {
        CheckProject();
        if (!TextAnimatorSettings.Instance)
        {
            TextAnimatorSetupWindow.FixSettingsFileNotFound();
            AssetDatabase.SaveAssetIfDirty(TextAnimatorSettings.Instance);
        }

        // 4.1.3 的管线生成入口是内部方法。只在包内仍为旧管线时运行，不写全局宏和相机。
        var state = Shapes.ShapesImportState.Instance;
        var pipeline = new SerializedObject(state).FindProperty("currentShaderRP");
        if (pipeline.intValue != 1)
        {
            var generate = typeof(Shapes.CodegenShaders).GetMethod("GenerateShadersAndMaterials",
                BindingFlags.NonPublic | BindingFlags.Static);
            var parameter = generate.GetParameters()[0].ParameterType;
            generate.Invoke(null, new[] { Enum.Parse(parameter, "URP") });
            AssetDatabase.SaveAssetIfDirty(state);
            foreach (var id in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Shapes/Shaders" }))
                AssetDatabase.SaveAssetIfDirty(new GUID(id));
        }

        // 插件默认会在构建时遍历场景。保留手工校验菜单，不改变原有构建流程。
        var settings = AttributesSettings();
        if (!settings.FindProperty("disableBuildValidation").boolValue)
        {
            settings.FindProperty("disableBuildValidation").boolValue = true;
            settings.ApplyModifiedPropertiesWithoutUndo();
            var target = settings.targetObject;
            target.GetType().GetMethod("SaveSettings", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(target, null);
        }

        var inspector = InspectorConfig.Instance;
        // 新工程首次安装时，Odin 可能只创建内存实例。存入其默认路径，重载后仍沿用这份分工。
        if (!AssetDatabase.Contains(inspector))
        {
            const string configPath = "Assets/Plugins/Sirenix/Odin Inspector/Config/Editor/InspectorConfig.asset";
            if (File.Exists(configPath))
                throw new InvalidOperationException("已有未被 Odin 读取的 InspectorConfig，请先核对文件");
            AssetDatabase.CreateAsset(inspector, configPath);
        }
        if (inspector.DefaultEditorBehaviour != InspectorDefaultEditors.None)
        {
            inspector.DefaultEditorBehaviour = InspectorDefaultEditors.None;
            EditorUtility.SetDirty(inspector);
            AssetDatabase.SaveAssetIfDirty(inspector);
            inspector.UpdateOdinEditors();
        }
        var mode = EditorOnlyModeConfig.Instance;
        if (!mode.IsEditorOnlyModeEnabled())
            mode.EnableEditorOnlyMode(true);
        Debug.Log("插件初始化结束，等待 Unity 完成重编译后执行检查");
    }

    /// <summary>读取 EditorAttributes 2.9.2 的内部设置单例</summary>
    /// <returns>可检查构建开关的序列化设置</returns>
    private static SerializedObject AttributesSettings()
    {
        var type = Type.GetType("EditorAttributes.Editor.EditorAttributesSettings, EditorAttributes.Editor", true);
        var property = type.GetProperty("instance", BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        return new SerializedObject((UnityEngine.Object)property.GetValue(null));
    }

    #endregion

    #region 接入验收

    /// <summary>检查实际加载的预制体、效果库、渲染管线分支和两个编辑器扩展的分工</summary>
    [MenuItem("Tools/暮色营地/插件/检查六个插件", false, 302)]
    public static void Verify()
    {
        CheckProject();
        var panel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Plugins/Graphy/Prefab/[Graphy].prefab");
        if (!panel || !panel.GetComponentInChildren<Tayx.Graphy.GraphyManager>(true))
            throw new InvalidOperationException("Graphy 面板缺失");
        foreach (var child in panel.GetComponentsInChildren<Transform>(true))
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(child.gameObject) > 0)
                throw new InvalidOperationException("Graphy 存在丢失脚本 " + child.name);
        if (!typeof(UnityEngine.UI.MaskableGraphic).IsAssignableFrom(typeof(AssetKits.ParticleImage.ParticleImage)))
            throw new InvalidOperationException("UI Particle Image 组件未加载");
        var text = TextAnimatorSettings.Instance;
        if (!text || !text.behaviors.defaultDatabase || !text.appearances.defaultDatabase ||
            !text.actions.defaultDatabase || !text.defaultStyleSheet || !typeof(TextAnimator_TMP).IsSubclassOf(typeof(MonoBehaviour)))
            throw new InvalidOperationException("Text Animator 的 TMP 集成或默认效果库缺失");
        if (!AttributesSettings().FindProperty("disableBuildValidation").boolValue)
            throw new InvalidOperationException("EditorAttributes 仍在构建时自动校验");
        if (InspectorConfig.Instance.DefaultEditorBehaviour != InspectorDefaultEditors.None ||
            !EditorOnlyModeConfig.Instance.IsEditorOnlyModeEnabled())
            throw new InvalidOperationException("请检查 Odin 的编辑器范围和仅编辑器模式");
        if (!AssetDatabase.Contains(InspectorConfig.Instance))
            throw new InvalidOperationException("Odin 检查器设置尚未保存到项目");
        var state = new SerializedObject(Shapes.ShapesImportState.Instance);
        if (state.FindProperty("currentShaderRP").intValue != 1 ||
            typeof(Shapes.Line).Assembly.GetType("Shapes.ShapesRenderFeature") == null)
            throw new InvalidOperationException("Shapes 尚未使用 URP");
        Debug.Log("暮色营地六个插件检查通过");
    }

    #endregion
}
