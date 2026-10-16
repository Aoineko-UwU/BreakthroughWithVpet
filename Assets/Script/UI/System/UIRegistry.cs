using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// UI注册表
/// - 以稳定的UI Key关联预制体、显示层级和实例行为，解除调用方对场景层级的依赖。
/// </summary>
[CreateAssetMenu(fileName = "UIRegistry", menuName = "项目/UI/UI注册表")]
public sealed class UIRegistry : ScriptableObject
{
    #region 注册配置

    /// <summary>所有可由UIManager统一打开的界面配置。</summary>
    [Tooltip("为每个界面配置唯一Key、预制体、层级和实例化策略。")]
    [SerializeField] private List<UIRegistration> registrations = new();

    /// <summary>只读访问当前注册配置，供编辑器检查和管理器使用。</summary>
    public IReadOnlyList<UIRegistration> Registrations => registrations;

    #endregion

    #region 注册查询

    /// <summary>
    /// 根据UI Key查找注册配置。
    /// </summary>
    /// <param name="key">界面的唯一Key。</param>
    /// <param name="registration">找到的注册配置。</param>
    /// <returns>找到有效配置时为true。</returns>
    public bool TryGet(string key, out UIRegistration registration)
    {
        registration = null;
        if (string.IsNullOrWhiteSpace(key))
            return false;

        foreach (UIRegistration item in registrations)
        {
            if (item != null && string.Equals(item.Key, key, StringComparison.Ordinal))
            {
                registration = item;
                return true;
            }
        }

        return false;
    }

    #endregion

    #region 编辑器校验

#if UNITY_EDITOR
    /// <summary>编辑器中检查空Key、重复Key和缺少预制体的配置。</summary>
    private void OnValidate()
    {
        HashSet<string> keys = new(StringComparer.Ordinal);
        foreach (UIRegistration registration in registrations)
        {
            if (registration == null)
                continue;

            if (string.IsNullOrWhiteSpace(registration.Key))
            {
                Debug.LogError($"UI注册表存在空Key：{name}", this);
                continue;
            }

            if (!keys.Add(registration.Key))
                Debug.LogError($"UI注册表存在重复Key：{registration.Key}", this);

            if (registration.Prefab == null)
                Debug.LogError($"UI注册表缺少预制体：{registration.Key}", this);
        }
    }
#endif

    #endregion
}

/// <summary>
/// 单个UI注册项
/// - 保存界面运行时创建所需的资源和行为配置。
/// </summary>
[Serializable]
public sealed class UIRegistration
{
    #region Inspector配置

    /// <summary>外部调用UIManager时使用的唯一Key。</summary>
    [Tooltip("界面的唯一标识，例如 MainMenu、Settings、About。")]
    [SerializeField] private string key;

    /// <summary>需要实例化的UI预制体。</summary>
    [Tooltip("必须挂载UIWindow组件的界面预制体。")]
    [SerializeField] private GameObject prefab;

    /// <summary>界面实例挂载的UI层级。</summary>
    [Tooltip("决定界面显示顺序和CloseTopUI的关闭优先级。")]
    [SerializeField] private UILayer layer = UILayer.Modal;

    /// <summary>界面的实例化策略。</summary>
    [Tooltip("Reuse复用单实例，NewInstance允许并存，Replace打开前关闭旧实例。")]
    [SerializeField] private UIInstanceMode instanceMode = UIInstanceMode.Reuse;

    /// <summary>关闭后是否缓存实例，避免重复创建。</summary>
    [Tooltip("启用后关闭界面只隐藏实例，再次打开时复用。")]
    [SerializeField] private bool cacheInstance = true;

    /// <summary>切换场景时是否自动关闭该界面。</summary>
    [Tooltip("场景切换后不需要继续保留的界面应保持开启。")]
    [SerializeField] private bool closeOnSceneChange = true;

    #endregion

    #region 运行时访问

    /// <summary>界面的唯一Key。</summary>
    public string Key => key;

    /// <summary>界面预制体。</summary>
    public GameObject Prefab => prefab;

    /// <summary>界面所属层级。</summary>
    public UILayer Layer => layer;

    /// <summary>界面实例化策略。</summary>
    public UIInstanceMode InstanceMode => instanceMode;

    /// <summary>关闭后是否缓存实例。</summary>
    public bool CacheInstance => cacheInstance;

    /// <summary>切换场景时是否自动关闭。</summary>
    public bool CloseOnSceneChange => closeOnSceneChange;

    #endregion
}
