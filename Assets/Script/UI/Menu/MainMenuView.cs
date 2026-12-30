using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>布局保存在 UI_Mainmenu。这里仅处理菜单演出、输入和场景回调。</summary>
public sealed class MainMenuView : MonoBehaviour
{
    [Tooltip("桌宠的营地对话框")]
    [SerializeField] private CampSpeech speech;
    [SerializeField] private Image titleImage;
    [SerializeField] private TMP_Text versionText;
    [SerializeField] private CanvasGroup menuBarGroup;
    [SerializeField] private Button startButton, aboutButton, guideButton, quitButton;
    [SerializeField] private List<Button> menuButtons;
    [SerializeField] private Image[] twinkles;

    private MainMenuController controller;
    private CanvasGroup window, titleGroup;
    private Vector2 titleRest, barRest;
    private RectTransform content, safeArea;
    private Sequence sequence;
    private float entranceOffset, entranceScale, barDrop, idle;
    private bool ready;

    public bool AcceptsSkyInput => ready && window.interactable && window.blocksRaycasts;

    /// <summary>把角色的屏幕位置交给安全区内的对白框。</summary>
    /// <param name="point">桌宠在当前相机中的屏幕坐标</param>
    public void ShowPetLine(Vector2 point)
    {
        if (AcceptsSkyInput) speech.Show(point);
    }

    private void Awake()
    {
        window = GetComponent<CanvasGroup>();
        titleGroup = titleImage.GetComponent<CanvasGroup>();
        content = (RectTransform)titleImage.transform.parent;
        safeArea = (RectTransform)content.parent;
        titleRest = titleImage.rectTransform.anchoredPosition;
        barRest = Bar.anchoredPosition;
    }

    private RectTransform Bar => (RectTransform)menuBarGroup.transform;

    public void BindController(MainMenuController owner)
    {
        if (controller != null)
        {
            startButton.onClick.RemoveListener(controller.OnClickBtn_Start);
            guideButton.onClick.RemoveListener(controller.OnClickBtn_OpenGuidePanel);
            aboutButton.onClick.RemoveListener(controller.OnClickBtn_OpenAboutPanel);
            quitButton.onClick.RemoveListener(controller.OnClickBtn_Quit);
        }
        controller = owner;
        if (owner == null) return;
        startButton.onClick.AddListener(owner.OnClickBtn_Start);
        guideButton.onClick.AddListener(owner.OnClickBtn_OpenGuidePanel);
        aboutButton.onClick.AddListener(owner.OnClickBtn_OpenAboutPanel);
        quitButton.onClick.AddListener(owner.OnClickBtn_Quit);
    }

    private void OnDestroy()
    {
        BindController(null);
        sequence?.Kill();
    }

    private void AllowInput(bool value)
    {
        ready = value;
        menuBarGroup.interactable = menuBarGroup.blocksRaycasts = value;
    }

    public void PlayIntro()
    {
        sequence?.Kill();
        speech.Hide();
        AllowInput(false);
        UIManager.Instance.GetComponent<UIRoot>().Transition.FadeFrom(new Color32(33, 37, 66, 255), .51f);
        titleGroup.alpha = menuBarGroup.alpha = versionText.alpha = 0;
        entranceOffset = 38;
        idle = 0;
        entranceScale = .95f;
        barDrop = 20;
        sequence = DOTween.Sequence().SetUpdate(true);
        sequence.Insert(.16f, titleGroup.DOFade(1, .46f));
        sequence.Insert(.16f, DOTween.To(() => entranceOffset, v => entranceOffset = v, 0f, .57f).SetEase(Ease.OutCubic));
        sequence.Insert(.16f, DOTween.To(() => entranceScale, v => entranceScale = v, 1f, .58f).SetEase(Ease.OutBack, 1.15f));
        sequence.Insert(.5f, DOTween.To(() => barDrop, v => barDrop = v, 0f, .36f).SetEase(Ease.OutCubic));
        sequence.Insert(.5f, menuBarGroup.DOFade(1, .28f));
        for (int i = 0; i < menuButtons.Count; ++i)
        {
            var group = menuButtons[i].GetComponent<CanvasGroup>();
            group.alpha = 0;
            sequence.Insert(.57f + i*.064f, group.DOFade(1, .31f).SetEase(Ease.OutCubic));
        }
        sequence.Insert(.82f, versionText.DOFade(1, .32f));
        sequence.OnComplete(() => AllowInput(true));
    }

    // 标题与天空分别计时，拖动与昼夜切换都不会改变标题的位置和大小。
    private void LateUpdate()
    {
        idle += Time.unscaledDeltaTime;
        float height = safeArea.rect.height / Mathf.Max(.1f, content.localScale.y);
        float extraHeight = Mathf.Max(0, height - content.rect.height);
        Bar.anchoredPosition = barRest - Vector2.up * (.4f * extraHeight + barDrop);
        titleImage.rectTransform.localScale = Vector3.one * entranceScale;
        titleImage.rectTransform.anchoredPosition = titleRest +
            Vector2.up * (entranceOffset + 4 * Mathf.Sin(idle * 1.48f));
        for (int i = 0; i < twinkles.Length; i++)
        {
            float phase = Mathf.Repeat(idle - 1.1f - i*.37f, 5.7f);
            float flash = phase < .62f ? Mathf.Sin(phase * Mathf.PI / .62f) : 0;
            twinkles[i].transform.localScale = Vector3.one * flash;
        }
    }

    public void FadeOut(float duration)
    {
        AllowInput(false);
        sequence?.Kill();
        sequence = DOTween.Sequence().SetUpdate(true);
        sequence.Join(titleGroup.DOFade(0, duration));
        sequence.Join(menuBarGroup.DOFade(0, duration));
        sequence.Join(DOTween.To(() => barDrop, v => barDrop = v, 24f, duration).SetEase(Ease.InQuad));
        sequence.Join(versionText.DOFade(0, duration));
    }
}
