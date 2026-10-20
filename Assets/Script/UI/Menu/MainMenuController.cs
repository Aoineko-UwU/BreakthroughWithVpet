using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 主菜单流程控制器
/// - 管理菜单入场、难度选择和进入游戏过渡；具体按钮视觉由MainMenuView负责。
/// </summary>
public sealed class MainMenuController : MonoBehaviour
{
    #region 流程配置

    /// <summary>主菜单视图预制体。</summary>
    [Tooltip("主菜单预制体上的MainMenuView组件。")]
    [SerializeField] private MainMenuView mainMenuView;

    /// <summary>菜单过渡使用的摄像机Transform。</summary>
    [Tooltip("菜单入场与进入游戏时移动的摄像机。")]
    [SerializeField] private Transform cameraTransform;

    /// <summary>进入游戏时移动的桌宠对象。</summary>
    [Tooltip("进入游戏过渡时播放出发动画并移动的桌宠对象。")]
    [SerializeField] private GameObject vpet;

    #endregion

    #region 流程状态

    /// <summary>进入游戏后阻止重复启动场景过渡。</summary>
    private bool startingGame;

    /// <summary>挂入全局UI根之前所属的菜单场景，用于释放场景页面。</summary>
    private Scene ownerScene;

    /// <summary>控制器持有的摄像机动画。</summary>
    private Tween cameraMotion;

    /// <summary>控制器持有的桌宠出发动画。</summary>
    private Tween departureMotion;

    #endregion

    #region 初始化与入场

    /// <summary>将主菜单根节点挂载到全局UI根的Screen层。</summary>
    private void Awake()
    {
        ownerScene = gameObject.scene;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
        UIManager manager = UIManager.GetOrCreate();
        UIRoot root = manager.GetComponent<UIRoot>();
        Transform screenLayer = root.GetLayer(UILayer.Screen);
        if (transform.parent != screenLayer)
            transform.SetParent(screenLayer, false);

        RectTransform rectTransform = transform as RectTransform;
        if (rectTransform != null)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }

        UIManager.RegisterSceneScreen(mainMenuView.GetComponent<UIWindow>());
    }

    /// <summary>初始化菜单视图并开始入场动画。</summary>
    private void Start()
    {
        Time.timeScale = 1f;
        mainMenuView.Initialize();
        StartCoroutine(PlayIntroRoutine());
    }

    /// <summary>原菜单场景卸载时释放挂在常驻UI根下的场景页面。</summary>
    /// <param name="scene">本次被卸载的场景。</param>
    private void OnSceneUnloaded(Scene scene)
    {
        if (scene == ownerScene)
            Destroy(gameObject);
    }

    /// <summary>清理本控制器的事件和动画，避免影响全局UI窗口的关闭回调。</summary>
    private void OnDestroy()
    {
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        cameraMotion?.Kill();
        departureMotion?.Kill();
    }

    /// <summary>播放摄像机、全屏过渡和主菜单视图的入场流程。</summary>
    /// <returns>串联菜单入场等待阶段的协程迭代器。</returns>
    private IEnumerator PlayIntroRoutine()
    {
        UIManager.FadeFromWhite(1.5f);

        cameraTransform.position = new Vector3(cameraTransform.position.x, 7f, cameraTransform.position.z);
        cameraMotion = cameraTransform.DOMove(new Vector3(cameraTransform.position.x, 0f, cameraTransform.position.z), 5f);

        AudioManager.Instance.AdjustBGMVolume(1f);
        AudioManager.Instance.ClearBGM();
        AudioManager.Instance.PlayBGM("MenuMusic");

        yield return new WaitForSeconds(3f);
        mainMenuView.PlayIntro();
        yield return new WaitForSeconds(5.2f);

        mainMenuView.SetButtonsInteractable(true);
        mainMenuView.SetButtonHoverEnabled(true);
    }

    #endregion

    #region 开始游戏与难度

    /// <summary>通过注册表打开难度窗口，传递本场景的游戏启动回调。</summary>
    public void OnClickBtn_Start()
    {
        if (startingGame)
            return;
        AudioManager.Instance.PlaySound("button_click");
        UIManager.OpenUI("Difficulty", (System.Action<GameDifficultyLevel>)SelectDifficulty);
    }

    /// <summary>设置难度并启动进入游戏过渡。</summary>
    /// <param name="difficulty">目标难度。</param>
    private void SelectDifficulty(GameDifficultyLevel difficulty)
    {
        if (this == null || startingGame)
            return;
        startingGame = true;
        GameDifficultySystem.Instance.SetDifficulty(difficulty);
        GameStart();
    }

    /// <summary>在难度窗口退场结束后开始桌宠出发与场景切换流程。</summary>
    private void GameStart()
    {
        vpet.GetComponent<Animator>().SetTrigger("start");
        StartCoroutine(StartAnimation());
    }

    /// <summary>播放进入游戏的淡出、桌宠移动和场景加载流程。</summary>
    /// <returns>串联进入游戏过渡阶段的协程迭代器。</returns>
    private IEnumerator StartAnimation()
    {
        mainMenuView.SetButtonsInteractable(false);
        mainMenuView.SetButtonHoverEnabled(false);
        mainMenuView.FadeOut(1f);

        yield return new WaitForSeconds(1.2f);
        UIManager.FadeToWhite(4f);
        departureMotion = vpet.transform.DOLocalMoveX(vpet.transform.localPosition.x + 15f, 7f);

        yield return new WaitForSeconds(2f);
        float duration = 2f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            AudioManager.Instance.AdjustBGMVolume(Mathf.Lerp(1f, 0f, elapsed / duration));
            yield return null;
        }

        AudioManager.Instance.PauseOrContinueBGM(true);
        AudioManager.Instance.AdjustBGMVolume(1f);
        yield return new WaitForSeconds(2.2f);

        SceneManager.LoadSceneAsync("1_GameScene");
    }

    #endregion

    #region 注册窗口入口

    /// <summary>通过UIManager打开设置窗口。</summary>
    public void OnClickBtn_OpenSettingPanel()
    {
        AudioManager.Instance.PlaySound("button_click");
        UIManager.OpenUI("Settings");
    }

    /// <summary>通过UIManager关闭设置窗口。</summary>
    public void OnClickBtn_CloseSettingPanel()
    {
        AudioManager.Instance.PlaySound("button_click");
        UIManager.CloseUI("Settings");
    }

    /// <summary>通过UIManager打开关于窗口。</summary>
    public void OnClickBtn_OpenAboutPanel()
    {
        AudioManager.Instance.PlaySound("button_click");
        UIManager.OpenUI("About");
    }

    /// <summary>打开教程窗口，由窗口自身负责翻页与滚动。</summary>
    public void OnClickBtn_OpenGuidePanel()
    {
        AudioManager.Instance.PlaySound("button_click");
        UIManager.OpenUI("Guide");
    }

    /// <summary>退出应用程序。</summary>
    public void OnClickBtn_Quit()
    {
        AudioManager.Instance.PlaySound("button_click");
        Application.Quit();
    }

    #endregion
}
