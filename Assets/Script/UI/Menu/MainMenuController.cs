using System.Collections;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 主菜单流程控制器
/// - 管理菜单入场、模式选择和进入游戏过渡；具体按钮视觉由MainMenuView负责
/// </summary>
public sealed class MainMenuController : MonoBehaviour
{
    #region 营地创建与菜单生命周期

    [Tooltip("主菜单唯一营地预制体")]
    [SerializeField] private MenuCampEnvironment campPrefab;
    /// <summary>本次主菜单创建的营地</summary>
    private MenuCampEnvironment camp;
    /// <summary>当前打开的主菜单视图</summary>
    private MainMenuView mainMenuView;
    /// <summary>是否已开始出发流程，用于阻止重复提交</summary>
    private bool startingGame, inCamp, switching;
    private static readonly string[] Modals = { "Settings", "Guide", "About", "Modes", "Difficulty", "Saves", "Accessories" };
    /// <summary>弹窗显示时背景不接收拖动或其他操作</summary>
    public bool HasModal
    {
        get
        {
            foreach (var key in Modals)
                if (UIManager.GetOpenUI(key)) return true;
            return false;
        }
    }
    /// <summary>允许切换菜单层级的稳定状态</summary>
    private bool Available => mainMenuView && mainMenuView.Ready && !startingGame && !switching &&
        !SceneTransit.Busy && !HasModal;
    /// <summary>起飞时的位置补间</summary>
    private Tween departureMotion;

    /// <summary>绑定菜单视图、营地和背景音乐</summary>
    /// <returns>冷启动时先预热当前进度对应的营地</returns>
    private IEnumerator Start()
    {
        Time.timeScale = 1f;
        var assets = AddressableManager.GetOrCreate();
        yield return assets.EnsureScene(SceneContent.Menu);
        if (assets.Active == null)
        {
            SceneTransit.Go(SceneContent.Menu);
            yield break;
        }
        var camera = Camera.main;
        if (!campPrefab || !camera)
        {
            Debug.LogError("请检查菜单营地预制体和主相机。", this);
            yield break;
        }

        UIWindow window = UIManager.OpenUI("MainMenu");
        mainMenuView = window != null ? window.GetComponent<MainMenuView>() : null;
        if (!mainMenuView)
        {
            Debug.LogError("主菜单注册项必须指向带有 MainMenuView 的预制体。", this);
            yield break;
        }

        mainMenuView.BindController(this);
        camp = Instantiate(campPrefab);
        camp.Initialize(camera, mainMenuView);
        mainMenuView.PlayIntro();
        AudioManager.Instance.ClearBGM();
        AudioManager.Instance.PlayMenuMusic();
    }

    /// <summary>处理退出当前弹窗的返回键</summary>
    private void Update()
    {
        // Esc 与 Android 返回键只退出弹窗，不能关闭主菜单本身。
        if (startingGame || switching || SceneTransit.Busy || !Input.GetKeyDown(KeyCode.Escape)) return;
        foreach (var key in Modals)
        {
            var window = UIManager.GetOpenUI(key);
            if (!window) continue;
            if (window.State == UIWindowState.Open && !(window is MenuSaveWindow saves && saves.CancelDelete()) &&
                !(window is MenuAccessoryWindow wardrobe && wardrobe.CancelSwap()))
                UIManager.CloseUI(key);
            return;
        }
        BackToTitle();
    }

    /// <summary>停止尚未结束的出发补间</summary>
    private void OnDestroy()
    {
        if (mainMenuView) mainMenuView.BindController(null);
        departureMotion?.Kill();
    }
    #endregion

    #region 开始游戏与模式

    /// <summary>空档先确认难度，已有存档直接进入近景</summary>
    public void OnClickBtn_Start()
    {
        if (!Available || inCamp) return;
        if (GameProgress.Current.ReadOnly) { OpenSlots(); return; }
        AudioManager.Instance.PlaySound("button_click");
        if (GameProgress.Current.Created) EnterCamp(false);
        else AskDifficulty(false);
    }

    /// <summary>选中空位后首次出发。关闭面板不会建档</summary>
    /// <param name="tutorial">由手册直接进入教学</param>
    private void AskDifficulty(bool tutorial)
    {
        UIManager.OpenUI("Difficulty", new MenuDifficultyWindow.Request
        {
            file = GameProgress.Current,
            enter = () => { if (this) EnterCamp(tutorial); }
        });
    }

    /// <summary>沿用当前环境和昼夜时间，过渡到营地</summary>
    /// <param name="tutorial">推进完毕后直接开始手册选择的教学</param>
    private void EnterCamp(bool tutorial)
    {
        inCamp = true;
        // 手册直接出发时沿用标题曲淡出，避免只响半秒的营地前奏。
        if (!tutorial) StartCoroutine(ChangeMusic(true));
        mainMenuView.Travel(camp, true, tutorial ? (System.Action)BeginTutorial : null);
    }

    /// <summary>从营地返回标题，允许重新选择存档</summary>
    public void BackToTitle()
    {
        if (!Available || !inCamp) return;
        inCamp = false;
        StartCoroutine(ChangeMusic(false));
        mainMenuView.Travel(camp, false);
    }

    /// <summary>在镜头推拉期间淡出旧曲，再淡入目标界面的音乐。</summary>
    /// <param name="enter">进入营地时为真，返回标题时为假。</param>
    /// <returns>跟随菜单动画使用不受暂停影响的时间。</returns>
    private IEnumerator ChangeMusic(bool enter)
    {
        var audio = AudioManager.Instance;
        const float half = .3f;
        for (float t = 0; t < half; t += Time.unscaledDeltaTime)
        {
            if (SceneTransit.Busy) yield break;
            audio.AdjustBGMVolume(1f - t / half);
            yield return null;
        }
        if (SceneTransit.Busy) yield break;
        audio.AdjustBGMVolume(0f);
        if (enter) audio.PlayBGM(SceneContent.CampMusic);
        else audio.PlayMenuMusic();
        for (float t = 0; t < half; t += Time.unscaledDeltaTime)
        {
            if (SceneTransit.Busy) yield break;
            audio.AdjustBGMVolume(t / half);
            yield return null;
        }
        audio.AdjustBGMVolume(1f);
    }

    /// <summary>打开当前账号的三位置选择器</summary>
    public void OpenSlots()
    {
        if (Available && !inCamp) UIManager.OpenUI("Saves", this);
    }

    /// <summary>切换存档前预热远景，避免失败时切到半加载的档位</summary>
    /// <param name="target">玩家刚刚确认的目标快照</param>
    public void SwitchTo(ProgressFile target)
    {
        if (!switching && !inCamp && !startingGame) StartCoroutine(ChangeProfile(target));
    }

    /// <summary>仅在主题改变时更换营地实例</summary>
    /// <param name="file">已选位置</param>
    /// <returns>等待新主题加载并释放旧主题的过程</returns>
    private IEnumerator ChangeProfile(ProgressFile file)
    {
        switching = true;
        mainMenuView.WaitForTheme(true);
        var assets = AddressableManager.GetOrCreate();
        var plan = SceneContent.ForMenu(file.Level);
        bool replace = assets.Active?.Theme != plan.Theme;
        if (replace) yield return assets.PrepareScene(plan);
        if ((replace && assets.Prepared != plan) || !GameProgress.SelectSlot(file))
            UIMessageService.ShowToast(GameWords.Get("switchError"));
        else if (replace)
        {
            assets.Activate(plan);
            var previous = camp;
            camp = Instantiate(campPrefab);
            camp.Initialize(Camera.main, mainMenuView);
            previous.gameObject.SetActive(false);
            Destroy(previous.gameObject);
            yield return null;
            assets.ReleaseUnused();
        }
        mainMenuView.WaitForTheme(false);
        switching = false;
    }

    /// <summary>首次询问与模式页使用同一面板</summary>
    public void OpenModes()
    {
        if (!Available || !inCamp) return;
        AudioManager.Instance.PlaySound("button_click");
        UIManager.OpenUI("Modes", this);
    }

    /// <summary>从手册或首次询问出发，空档仍然需要玩家明确选择难度</summary>
    public void ReplayTutorial()
    {
        if (!this || startingGame || switching) return;
        if (GameProgress.Current.ReadOnly) { UIManager.OpenUI("Saves", this); return; }
        if (!GameProgress.Current.Created) AskDifficulty(true);
        else BeginTutorial();
    }

    /// <summary>模式窗口关闭后开始教学转场</summary>
    private void BeginTutorial()
    {
        if (this == null || startingGame)
            return;
        startingGame = true;
        GameProgress.BeginAdventure();
        SceneTransit.Prewarm();
        camp.Depart();
        StartCoroutine(StartAnimation());
    }

    /// <summary>依次播放睡醒、待机、起飞和空中动作</summary>
    /// <returns>控制出发动作及场景切换时机的迭代器</returns>
    private IEnumerator StartAnimation()
    {
        mainMenuView.FadeOut(.38f);
        var pet = camp.Sleeper;
        var animator = pet.GetComponent<Animator>();
        yield return new WaitForSeconds(.89f);
        animator.Play("Rest", 0, 0);
        yield return new WaitForSeconds(.52f);
        animator.Play("Lift", 0, 0);
        departureMotion = DOTween.Sequence()
            .Append(pet.DOLocalMoveY(pet.localPosition.y - 3, .12f).SetEase(Ease.OutSine))
            .Append(pet.DOLocalMoveY(212, 1.12f).SetEase(Ease.InQuad))
            .Join(pet.DOLocalMoveX(64, 1.12f).SetEase(Ease.InOutSine));
        yield return new WaitForSeconds(.35f);
        animator.Play("Fly", 0, 0);
        for (float t = 0; t < .91f; t += Time.deltaTime)
        {
            AudioManager.Instance.AdjustBGMVolume(1 - t / .91f);
            yield return null;
        }
        SceneTransit.Go(TutorialProgress.SceneName);
    }
    #endregion

    #region 注册窗口入口

    /// <summary>通过UIManager打开设置窗口</summary>
    public void OnClickBtn_OpenSettingPanel()
    {
        AudioManager.Instance.PlaySound("button_click");
        UIManager.OpenUI("Settings");
    }

    /// <summary>通过UIManager关闭设置窗口</summary>
    public void OnClickBtn_CloseSettingPanel()
    {
        AudioManager.Instance.PlaySound("button_click");
        UIManager.CloseUI("Settings");
    }

    /// <summary>通过UIManager打开关于窗口</summary>
    public void OnClickBtn_OpenAboutPanel()
    {
        AudioManager.Instance.PlaySound("button_click");
        UIManager.OpenUI("About");
    }

    /// <summary>打开教程窗口，由窗口自身负责翻页与滚动</summary>
    public void OnClickBtn_OpenGuidePanel()
    {
        AudioManager.Instance.PlaySound("button_click");
        if (Available) UIManager.OpenUI("Guide", this);
    }

    /// <summary>退出应用程序</summary>
    public void OnClickBtn_Quit()
    {
        AudioManager.Instance.PlaySound("button_click");
        Application.Quit();
    }

    #endregion
}
