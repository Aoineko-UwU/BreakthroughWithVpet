using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 场景资源清单
/// - 将营地远景、主题背景与单关实例分开寻址，正式关卡只需提供稳定编号及地址
/// </summary>
public sealed class SceneContent
{
    #region 目标与资源地址

    /// <summary>菜单场景名</summary>
    public const string Menu = "0_MainMenu";
    /// <summary>标题页轮播曲目。和营地共用场景，切换存档时仍需保留整组地址</summary>
    public static readonly IReadOnlyList<string> MenuPlaylist = Array.AsReadOnly(new[]
    {
        "bgm_Mainmenu_01", "bgm_Mainmenu_02", "bgm_Mainmenu_03"
    });
    /// <summary>进入冒险营地后循环播放的单曲</summary>
    public const string CampMusic = "bgm_Camp";
    /// <summary>为商店预留，商店开放后再按需加载</summary>
    public const string ShopMusic = "bgm_Shop";
    /// <summary>可领取永久背包的关卡编号</summary>
    public const string FirstForest = "Forest/1-1";
    /// <summary>场景、主题、关卡及实际地址</summary>
    public readonly string Scene, Theme, Level, Background, Prefab, Music;
    /// <summary>是否仅加载营地所需的远景</summary>
    public bool IsMenu => Scene == Menu;
    /// <summary>教学复用森林远景，奖励不计入正式关卡</summary>
    public bool IsTutorial => Scene == TutorialProgress.SceneName;
    /// <summary>森林关卡使用的岸线，山和湖在其后独立绘制</summary>
    public const string ForestShore = "Theme/Forest/Shore";
    /// <summary>仅森林营地和采用湖岸的关卡需要叠画日照稿</summary>
    private bool UsesForestLake => Theme == "Forest" && (IsMenu || Background == ForestShore);
    /// <summary>远山和湖水在菜单、教学与森林关卡之间复用</summary>
    public string Lake => UsesForestLake ? "Camp/Forest/Lake" : null;
    /// <summary>正午的湖面、近岸和菜单松林随各自暮色层一起预热</summary>
    public string DayLake => UsesForestLake ? Lake + "Day" : null;
    /// <summary>菜单岬角或关卡岸线的日照稿</summary>
    public string DayBackground => UsesForestLake ? Background + "Day" : null;
    /// <summary>森林营地专用的前景日照稿</summary>
    public string DayTrees => Trees == null ? null : Trees + "Day";
    /// <summary>森林营地独立的树影</summary>
    public string Trees => IsMenu && Theme == "Forest" ? "Camp/Forest/Pines" : null;

    /// <summary>构造只读的过渡清单，防止预热期间变更资源地址</summary>
    /// <param name="scene">场景名</param>
    /// <param name="theme">主题名</param>
    /// <param name="level">存档使用的关卡编号</param>
    /// <param name="background">主题背景地址</param>
    /// <param name="prefab">单关预制体地址</param>
    /// <param name="music">背景音频地址</param>
    private SceneContent(string scene, string theme, string level, string background, string prefab, string music)
    {
        Scene = scene;
        Theme = theme;
        Level = level;
        Background = background;
        Prefab = prefab;
        Music = music;
    }

    /// <summary>从稳定编号选取主题，未知进度安全回到森林</summary>
    /// <param name="level">形如 Forest/1-1 的关卡编号</param>
    /// <returns>菜单与主题地址共用的主题名</returns>
    public static string ThemeOf(string level)
    {
        string theme = level?.Split('/')[0];
        return theme is "Desert" or "Mountain" or "Winter" ? theme : "Forest";
    }

    /// <summary>从目标位置预热营地，资源就绪前不改变当前存档</summary>
    /// <param name="level">该位置最近到过的关卡</param>
    /// <returns>对应主题的菜单清单</returns>
    public static SceneContent ForMenu(string level)
    {
        string theme = ThemeOf(level);
        return new SceneContent(Menu, theme, "", "Camp/" + theme + "/Vista", null, CampMusic);
    }

    /// <summary>为菜单或教学准备实际资源，正式关卡重试时沿用上次清单</summary>
    /// <param name="target">目标场景名</param>
    /// <returns>本次切换需要的资源</returns>
    public static SceneContent ForScene(string target)
    {
        if (target == Menu) return ForMenu(GameProgress.Current.Level);
        if (target == TutorialProgress.SceneName)
            return new SceneContent(target, "Forest", "Tutorial", ForestShore, "Level/Tutorial/Grove", "bgm_Tutorial");
        var active = AddressableManager.Instance?.Active;
        if (active != null && active.Scene == target) return active;
        throw new ArgumentException("正式关卡需要提供关卡清单", nameof(target));
    }

    /// <summary>给后续可复用关卡场景构造地址，配置不直接持有预制体</summary>
    /// <param name="scene">关卡壳场景名</param>
    /// <param name="level">主题与稳定关卡编号</param>
    /// <param name="background">主题共用的远景地址</param>
    /// <param name="prefab">单关实例地址</param>
    /// <param name="music">该关音乐地址</param>
    /// <returns>独立的关卡加载清单</returns>
    public static SceneContent ForLevel(string scene, string level, string background, string prefab, string music)
    {
        if (string.IsNullOrWhiteSpace(scene) || scene == Menu || scene == TutorialProgress.SceneName ||
            string.IsNullOrWhiteSpace(level) || !level.StartsWith(ThemeOf(level) + "/", StringComparison.Ordinal) ||
            level.EndsWith("/", StringComparison.Ordinal) || string.IsNullOrWhiteSpace(background) ||
            string.IsNullOrWhiteSpace(prefab) || string.IsNullOrWhiteSpace(music))
            throw new ArgumentException("请检查关卡编号、场景和资源地址");
        return new SceneContent(scene, ThemeOf(level), level, background, prefab, music);
    }

    #endregion
}
