using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 主菜单视图
/// - 协调标题、菜单栏入场与桌宠梦话的显示
/// </summary>
public sealed class MainMenuView : MonoBehaviour
{
    #region 配置与运行状态

    [Tooltip("桌宠的营地对话框")]
    [SerializeField] private CampSpeech speech;
    [Tooltip("标题精灵所在图像")]
    [SerializeField] private Image titleImage;
    [Tooltip("右下角版本文本")]
    [SerializeField] private TMP_Text versionText;
    [Tooltip("底部菜单栏的交互与透明度组件")]
    [SerializeField] private CanvasGroup menuBarGroup;
    [Tooltip("开始、关于、指南与退出按钮")]
    [SerializeField] private Button startButton, aboutButton, guideButton, quitButton;
    [Tooltip("按入场顺序排列的按钮")]
    [SerializeField] private List<Button> menuButtons;
    [Tooltip("标题上的闪烁装饰图像")]
    [SerializeField] private Image[] twinkles;

    [SerializeField, Tooltip("标题存档入口和营地操作区")]
    private CanvasGroup slotGroup, campGroup;
    [SerializeField, Tooltip("存档、返回标题、开始冒险和手册按钮")]
    private Button slotButton, backTitle, adventure, campGuide;
    [SerializeField, Tooltip("标题主操作、档号、营地难度、金币与饰品位")]
    private TMP_Text startCaption, slotCaption, campName, coins, gear;

    /// <summary>接收按钮事件的流程控制器</summary>
    private MainMenuController controller;
    /// <summary>窗口和标题的透明度组件</summary>
    private CanvasGroup window, titleGroup;
    /// <summary>标题和菜单栏的静止锚点</summary>
    private Vector2 titleRest, barRest;
    /// <summary>内容区域和安全区</summary>
    private RectTransform content, safeArea;
    /// <summary>当前入场或退场时间线</summary>
    private Sequence sequence;
    /// <summary>标题位移、缩放、菜单栏位移和待机计时</summary>
    private float entranceOffset, entranceScale, barDrop, idle;
    /// <summary>入场是否结束并允许输入</summary>
    private bool ready, inside;
    [SerializeField, Tooltip("有永久收藏后开放的饰品入口")] private Button accessories;
    [SerializeField, Tooltip("尚未开放的商店入口")] private RectTransform shop;
    private RectTransform dock;
    private Vector2 dockHome;
    /// <summary>标题与营地均使用同一输入锁</summary>
    public bool Ready => ready;

    /// <summary>窗口允许营地接收点击或拖动的条件</summary>
    public bool AcceptsSkyInput => ready && window.interactable && window.blocksRaycasts && controller && !controller.HasModal;

    #endregion

    #region 视图绑定与输入

    /// <summary>把角色的屏幕位置交给安全区内的对白框。</summary>
    /// <param name="point">桌宠在当前相机中的屏幕坐标</param>
    public void ShowPetLine(Vector2 point)
    {
        if (AcceptsSkyInput) speech.Show(point);
    }

    /// <summary>缓存组件、锚点和布局参照</summary>
    private void Awake()
    {
        window = GetComponent<CanvasGroup>();
        titleGroup = titleImage.GetComponent<CanvasGroup>();
        content = (RectTransform)titleImage.transform.parent;
        safeArea = (RectTransform)content.parent;
        titleRest = titleImage.rectTransform.anchoredPosition;
        barRest = Bar.anchoredPosition;
        dock = (RectTransform)campGroup.transform.Find("Actions");
        dockHome = dock.anchoredPosition;
        campGroup.gameObject.SetActive(false);
        slotButton.onClick.AddListener(() => controller.OpenSlots());
        adventure.onClick.AddListener(() => controller.OpenModes());
        accessories.onClick.AddListener(OpenAccessories);
        backTitle.onClick.AddListener(() => controller.BackToTitle());
        campGuide.onClick.AddListener(() => controller.OnClickBtn_OpenGuidePanel());
    }

    /// <summary>只从已入营且拥有收藏的存档打开仓库</summary>
    private void OpenAccessories()
    {
        if (!inside || !AcceptsSkyInput || SceneTransit.Busy || !GameProgress.Current.Created ||
            GameProgress.Current.Data.owned.Count == 0) return;
        speech.Hide();
        AudioManager.Instance.PlaySound("button_click");
        UIManager.OpenUI("Accessories", this);
    }

    /// <summary>底部菜单栏的矩形变换</summary>
    private RectTransform Bar => (RectTransform)menuBarGroup.transform;

    /// <summary>注册控制器的按钮事件</summary>
    /// <param name="owner">接收点击事件的主菜单控制器</param>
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

    /// <summary>注销事件并结束未完成的时间线</summary>
    private void OnDestroy()
    {
        BindController(null);
        sequence?.Kill();
    }

    /// <summary>同步菜单交互状态和营地输入许可</summary>
    /// <param name="value">是否允许交互</param>
    private void AllowInput(bool value)
    {
        ready = value;
        menuBarGroup.interactable = menuBarGroup.blocksRaycasts = value && !inside;
        slotGroup.interactable = slotGroup.blocksRaycasts = value && !inside;
        campGroup.interactable = campGroup.blocksRaycasts = value && inside;
    }

    #endregion

    #region 入场、待机和退场

    /// <summary>依次显示标题和操作栏，完成后开放交互</summary>
    public void PlayIntro()
    {
        sequence?.Kill();
        speech.Hide();
        AllowInput(false);
        if (!SceneTransit.Busy)
            UIManager.Instance.GetComponent<UIRoot>().Transition.FadeFrom(new Color32(28, 23, 47, 255), .78f);
        RefreshProfile();
        titleGroup.alpha = menuBarGroup.alpha = versionText.alpha = slotGroup.alpha = 0;
        entranceOffset = 46;
        idle = 0;
        entranceScale = .91f;
        barDrop = 32;
        sequence = DOTween.Sequence().SetUpdate(true);
        sequence.Insert(.32f, titleGroup.DOFade(1, .55f).SetEase(Ease.InOutSine));
        sequence.Insert(.29f, DOTween.To(() => entranceOffset, v => entranceOffset = v, 0f, .76f).SetEase(Ease.OutCubic));
        sequence.Insert(.29f, DOTween.To(() => entranceScale, v => entranceScale = v, 1f, .81f).SetEase(Ease.OutBack, 1.15f));
        sequence.Insert(.78f, DOTween.To(() => barDrop, v => barDrop = v, 0f, .48f).SetEase(Ease.OutCubic));
        sequence.Insert(.78f, menuBarGroup.DOFade(1, .28f));
        for (int i = 0; i < menuButtons.Count; ++i)
        {
            var group = menuButtons[i].GetComponent<CanvasGroup>();
            group.alpha = 0;
            sequence.Insert(.84f + i*.067f, group.DOFade(1, .31f).SetEase(Ease.OutCubic));
        }
        sequence.Insert(1.08f, versionText.DOFade(1, .32f));
        sequence.Insert(.96f, slotGroup.DOFade(1, .32f));
        sequence.OnComplete(() => AllowInput(true));
        if (SceneTransit.Covering) sequence.Pause();
    }

    // 标题与天空分别计时，拖动与昼夜切换都不会改变标题的位置和大小。
    /// <summary>叠加待机动效并更新菜单布局</summary>
    private void LateUpdate()
    {
        if (SceneTransit.Covering) return;
        if (!ready && sequence != null && sequence.IsActive() && !sequence.IsPlaying()) sequence.Play();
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

    /// <summary>显示本档的状态，重新开启时从存档刷新</summary>
    public void RefreshProfile()
    {
        var file = GameProgress.Current;
        var body = file.Data;
        startCaption.text = GameWords.Get(file.ReadOnly ? "slotSelect" : file.Created ? "enterCamp" : "start");
        slotCaption.text = string.Format(GameWords.Get("slotName"), file.Slot);
        campName.text = string.Format(GameWords.Get("campChosen"), file.Slot,
            file.Created ? GameWords.Get(body.difficulty) : "");
        coins.text = string.Format(GameWords.Get("campWallet"), body.coins);
        // 新档收拢菜单，首次拿到饰品时再显示入口和佩戴数量。
        bool show = body.owned.Count > 0;
        accessories.gameObject.SetActive(show);
        gear.gameObject.SetActive(show);
        dock.sizeDelta = new Vector2(show ? 1348 : 926, 146);
        ((RectTransform)adventure.transform).anchoredPosition = new Vector2(show ? -422 : -211, 0);
        shop.anchoredPosition = new Vector2(show ? 437 : 240, 0);
        ((RectTransform)campName.transform.parent).sizeDelta = new Vector2(show ? 818 : 584, 94);
        campName.rectTransform.anchoredPosition = new Vector2(show ? -241 : -121, 0);
        coins.rectTransform.anchoredPosition = new Vector2(show ? 41 : 149, 0);
        gear.text = string.Format(GameWords.Get("campEquip"), body.equipped.FindAll(id => !string.IsNullOrEmpty(id)).Count,
            body.equipped.Count);
    }

    /// <summary>等待目标存档的营地远景，关闭全部菜单输入</summary>
    /// <param name="blocked">是否正在换档</param>
    public void WaitForTheme(bool blocked)
    {
        speech.Hide();
        AllowInput(!blocked);
        if (!blocked) RefreshProfile();
    }

    /// <summary>让标题和近景营地沿同一时间线交替显示</summary>
    /// <param name="camp">本次使用的营地实例</param>
    /// <param name="enter">进入营地或拉回标题</param>
    /// <param name="done">退场结束后的可选操作</param>
    public void Travel(MenuCampEnvironment camp, bool enter, System.Action done = null)
    {
        sequence?.Kill();
        speech.Hide();
        inside = enter;
        AllowInput(false);
        RefreshProfile();
        campGroup.gameObject.SetActive(true);
        float title = enter ? 0 : 1;
        campGroup.alpha = enter ? 0 : 1;
        dock.anchoredPosition = dockHome - Vector2.up * (enter ? 38 : 0);
        sequence = DOTween.Sequence().SetUpdate(true);
        sequence.Insert(0, DOTween.To(() => camp.Approach, v => camp.Approach = v, 1 - title, .69f)
            .SetEase(Ease.InOutCubic));
        float when = enter ? 0 : .27f;
        sequence.Insert(when, titleGroup.DOFade(title, .32f));
        sequence.Insert(when, menuBarGroup.DOFade(title, .29f));
        sequence.Insert(when, slotGroup.DOFade(title, .29f));
        sequence.Insert(when, versionText.DOFade(title, .29f));
        sequence.Insert(when, DOTween.To(() => entranceOffset, v => entranceOffset = v, enter ? 38 : 0,
            .36f).SetEase(Ease.OutCubic));
        sequence.Insert(when, DOTween.To(() => barDrop, v => barDrop = v, enter ? 32 : 0, .33f));
        sequence.Insert(enter ? .29f : 0, campGroup.DOFade(1 - title, .31f));
        sequence.Insert(enter ? .26f : 0, dock.DOAnchorPosY(dockHome.y - (enter ? 0 : 38), .38f)
            .SetEase(Ease.OutCubic));
        sequence.OnComplete(() =>
        {
            campGroup.gameObject.SetActive(enter);
            AllowInput(true);
            done?.Invoke();
        });
    }

    /// <summary>关闭输入并在指定时间内淡出菜单</summary>
    /// <param name="duration">淡出秒数</param>
    public void FadeOut(float duration)
    {
        AllowInput(false);
        sequence?.Kill();
        sequence = DOTween.Sequence().SetUpdate(true);
        sequence.Join(titleGroup.DOFade(0, duration));
        sequence.Join(menuBarGroup.DOFade(0, duration));
        sequence.Join(DOTween.To(() => barDrop, v => barDrop = v, 24f, duration).SetEase(Ease.InQuad));
        sequence.Join(versionText.DOFade(0, duration));
        sequence.Join(slotGroup.DOFade(0, duration));
        sequence.Join(campGroup.DOFade(0, duration));
        speech.Hide();
    }

    #endregion
}
