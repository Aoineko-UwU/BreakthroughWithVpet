using TMPro;
using UnityEngine;
using UnityEngine.UI;

#region 显示与音量设置

/// <summary>
/// 设置面板
/// - 同步显示选项、平台布局和音量读数
/// </summary>
public sealed class SettingsPanel : MonoBehaviour
{
    [Tooltip("每一行的前一个与后一个选项按钮")]
    [SerializeField] private Button[] previous, next;
    [Tooltip("帧率、画质及窗口模式对应的文本")]
    [SerializeField] private TMP_Text[] values;
    [Tooltip("仅桌面可见的窗口设置行与面板容器")]
    [SerializeField] private RectTransform desktopRow, panel;
    [Tooltip("音乐和音效滑杆")]
    [SerializeField] private Slider music, effects;
    [Tooltip("音乐和音效的百分比标签")]
    [SerializeField] private TMP_Text musicLevel, effectsLevel;

    /// <summary>注册选项切换与音量显示事件</summary>
    private void Awake()
    {
        for (int i = 0; i < values.Length; ++i)
        {
            int row = i;
            previous[i].onClick.AddListener(() => Change(row, -1));
            next[i].onClick.AddListener(() => Change(row, 1));
        }
        music.onValueChanged.AddListener(v => musicLevel.text = Percent(v));
        effects.onValueChanged.AddListener(v => effectsLevel.text = Percent(v));
    }

    /// <summary>根据当前平台和已存选项刷新面板</summary>
    private void OnEnable()
    {
        Layout(DisplayOptions.Mobile);
        if (AudioManager.Instance)
        {
            music.SetValueWithoutNotify(AudioManager.Instance.GetCurrentBgmVolume());
            effects.SetValueWithoutNotify(AudioManager.Instance.GetCurrentSfxVolume());
        }
        Refresh();
    }

    /// <summary>隐藏移动端不适用的设置并调整面板高度</summary>
    /// <param name="mobile">是否使用移动端布局</param>
    private void Layout(bool mobile)
    {
        desktopRow.gameObject.SetActive(!mobile);
        panel.sizeDelta = new Vector2(840, mobile ? 514 : 606);
    }

    /// <summary>按行和方向切换选项</summary>
    /// <param name="row">设置行号，依次对应帧率、画质和窗口</param>
    /// <param name="delta">选项偏移，负一为上一项，正一为下一项</param>
    private void Change(int row, int delta)
    {
        int current = row == 0 ? DisplayOptions.Rate : row == 1 ? DisplayOptions.Quality : DisplayOptions.Window;
        DisplayOptions.Select(row, current + delta);
        AudioManager.Instance.PlaySound("button_click");
        Refresh();
    }

    /// <summary>将归一化音量转换成整数百分比</summary>
    /// <param name="value">归一化音量</param>
    /// <returns>带百分号的音量读数</returns>
    private static string Percent(float value) => Mathf.RoundToInt(value * 100) + "%";

    /// <summary>用当前选项更新文本</summary>
    private void Refresh()
    {
        int fps = DisplayOptions.Rates[DisplayOptions.Rate];
        values[0].text = fps < 0 ? GameWords.Get("unlimited") : fps + " FPS";
        values[1].text = GameWords.Get(DisplayOptions.Presets[DisplayOptions.Quality]);
        values[2].text = GameWords.Get(DisplayOptions.Modes[DisplayOptions.Window]);
        musicLevel.text = Percent(music.value);
        effectsLevel.text = Percent(effects.value);
    }

    /// <summary>关闭设置时保存偏好</summary>
    private void OnDisable() => PlayerPrefs.Save();
}

#endregion
