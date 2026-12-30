using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SettingsPanel : MonoBehaviour
{
    [SerializeField] private Button[] previous, next;
    [SerializeField] private TMP_Text[] values;
    [SerializeField] private RectTransform desktopRow, panel;
    [SerializeField] private Slider music, effects;
    [SerializeField] private TMP_Text musicLevel, effectsLevel;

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

    private void Layout(bool mobile)
    {
        desktopRow.gameObject.SetActive(!mobile);
        panel.sizeDelta = new Vector2(840, mobile ? 514 : 606);
    }

    private void Change(int row, int delta)
    {
        int current = row == 0 ? DisplayOptions.Rate : row == 1 ? DisplayOptions.Quality : DisplayOptions.Window;
        DisplayOptions.Select(row, current + delta);
        AudioManager.Instance.PlaySound("button_click");
        Refresh();
    }

    private static string Percent(float value) => Mathf.RoundToInt(value * 100) + "%";

    private void Refresh()
    {
        int fps = DisplayOptions.Rates[DisplayOptions.Rate];
        values[0].text = fps < 0 ? GameWords.Get("unlimited") : fps + " FPS";
        values[1].text = GameWords.Get(DisplayOptions.Presets[DisplayOptions.Quality]);
        values[2].text = GameWords.Get(DisplayOptions.Modes[DisplayOptions.Window]);
        musicLevel.text = Percent(music.value);
        effectsLevel.text = Percent(effects.value);
    }

    private void OnDisable() => PlayerPrefs.Save();
}
