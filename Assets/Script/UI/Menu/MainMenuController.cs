using System.Collections;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// 主菜单流程控制器
/// - 管理菜单入场、难度选择和进入游戏过渡；具体按钮视觉由MainMenuView负责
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
    private bool startingGame;
    /// <summary>起飞时的位置补间</summary>
    private Tween departureMotion;

    /// <summary>绑定菜单视图、营地和背景音乐</summary>
    private void Start()
    {
        Time.timeScale = 1f;
        var camera = Camera.main;
        if (!campPrefab || !camera)
        {
            Debug.LogError("请检查菜单营地预制体和主相机。", this);
            return;
        }

        UIWindow window = UIManager.OpenUI("MainMenu");
        mainMenuView = window != null ? window.GetComponent<MainMenuView>() : null;
        if (!mainMenuView)
        {
            Debug.LogError("主菜单注册项必须指向带有 MainMenuView 的预制体。", this);
            return;
        }

        mainMenuView.BindController(this);
        camp = Instantiate(campPrefab);
        camp.Initialize(camera, mainMenuView);
        mainMenuView.PlayIntro();
        AudioManager.Instance.AdjustBGMVolume(1f);
        AudioManager.Instance.ClearBGM();
        AudioManager.Instance.PlayBGM("MenuMusic");
    }

    /// <summary>处理退出当前弹窗的返回键</summary>
    private void Update()
    {
        // Esc 与 Android 返回键只退出弹窗，不能关闭主菜单本身。
        if (startingGame || SceneTransit.Busy || !Input.GetKeyDown(KeyCode.Escape)) return;
        foreach (var key in new[] { "Settings", "Guide", "About", "Difficulty" })
            if (UIManager.GetOpenUI(key)) { UIManager.CloseUI(key); break; }
    }

    /// <summary>停止尚未结束的出发补间</summary>
    private void OnDestroy()
    {
        if (mainMenuView) mainMenuView.BindController(null);
        departureMotion?.Kill();
    }
    #endregion

    #region 开始游戏与难度

    /// <summary>通过注册表打开难度窗口，传递本场景的游戏启动回调</summary>
    public void OnClickBtn_Start()
    {
        if (startingGame)
            return;
        AudioManager.Instance.PlaySound("button_click");
        UIManager.OpenUI("Difficulty", (System.Action<GameDifficultyLevel>)SelectDifficulty);
    }

    /// <summary>设置难度并启动进入游戏过渡</summary>
    /// <param name="difficulty">目标难度</param>
    private void SelectDifficulty(GameDifficultyLevel difficulty)
    {
        if (this == null || startingGame)
            return;
        startingGame = true;
        GameDifficultySystem.Instance.SetDifficulty(difficulty);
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
        SceneTransit.Go("1_GameScene");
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
        UIManager.OpenUI("Guide");
    }

    /// <summary>退出应用程序</summary>
    public void OnClickBtn_Quit()
    {
        AudioManager.Instance.PlaySound("button_click");
        Application.Quit();
    }

    #endregion
}
