using System.Collections;
using DG.Tweening;
using UnityEngine;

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

    #region 过渡期面板引用

    /// <summary>尚未迁移为独立UI预制体的关于面板。</summary>
    [SerializeField] private GameObject aboutPanel;

    /// <summary>尚未迁移为独立UI预制体的教程第一页。</summary>
    [SerializeField] private GameObject guidePanel01;

    /// <summary>尚未迁移为独立UI预制体的教程第二页。</summary>
    [SerializeField] private GameObject guidePanel02;

    /// <summary>尚未迁移为独立UI预制体的难度选择面板。</summary>
    [SerializeField] private GameObject difficultyPanel;

    #endregion

    #region 初始化与入场

    /// <summary>将主菜单根节点挂载到全局UI根的Screen层。</summary>
    private void Awake()
    {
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

    /// <summary>初始化菜单视图、过渡期面板并开始入场动画。</summary>
    private void Start()
    {
        Time.timeScale = 1f;
        mainMenuView.Initialize();
        InitializeLegacyPanels();
        StartCoroutine(PlayIntroRoutine());
    }

    /// <summary>关闭当前仍由旧逻辑维护的面板。</summary>
    private void InitializeLegacyPanels()
    {
        if (aboutPanel != null)
            aboutPanel.SetActive(false);
        if (guidePanel01 != null)
            guidePanel01.SetActive(false);
        if (guidePanel02 != null)
            guidePanel02.SetActive(false);
        if (difficultyPanel != null)
            difficultyPanel.SetActive(false);
    }

    /// <summary>播放摄像机、全屏过渡和主菜单视图的入场流程。</summary>
    /// <returns>串联菜单入场等待阶段的协程迭代器。</returns>
    private IEnumerator PlayIntroRoutine()
    {
        UIManager.FadeFromWhite(1.5f);

        cameraTransform.position = new Vector3(cameraTransform.position.x, 7f, cameraTransform.position.z);
        cameraTransform.DOMove(new Vector3(cameraTransform.position.x, 0f, cameraTransform.position.z), 5f);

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

    /// <summary>打开暂未迁移的难度选择面板。</summary>
    public void OnClickBtn_Start()
    {
        AudioManager.Instance.PlaySound("button_click");
        if (difficultyPanel != null)
            difficultyPanel.SetActive(true);
    }

    /// <summary>选择简单难度并开始游戏。</summary>
    public void OnClickBtn_SelectDif_Eazy()
    {
        SelectDifficulty(GameDifficultyLevel.Easy);
    }

    /// <summary>选择普通难度并开始游戏。</summary>
    public void OnClickBtn_SelectDif_Normal()
    {
        SelectDifficulty(GameDifficultyLevel.Normal);
    }

    /// <summary>选择困难难度并开始游戏。</summary>
    public void OnClickBtn_SelectDif_Hard()
    {
        SelectDifficulty(GameDifficultyLevel.Hard);
    }

    /// <summary>关闭难度选择面板。</summary>
    public void OnClickBtn_SelectDif_Close()
    {
        AudioManager.Instance.PlaySound("button_click");
        if (difficultyPanel != null)
            difficultyPanel.SetActive(false);
    }

    /// <summary>设置难度并启动进入游戏过渡。</summary>
    /// <param name="difficulty">目标难度。</param>
    private void SelectDifficulty(GameDifficultyLevel difficulty)
    {
        AudioManager.Instance.PlaySound("button_click");
        GameDifficultySystem.Instance.SetDifficulty(difficulty);
        GameStart();
    }

    /// <summary>关闭难度面板并开始桌宠出发与场景切换流程。</summary>
    private void GameStart()
    {
        if (difficultyPanel != null)
            difficultyPanel.SetActive(false);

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
        vpet.transform.DOLocalMoveX(vpet.transform.position.x + 15f, 7f);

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

        DOTween.KillAll();
        UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("1_GameScene");
    }

    #endregion

    #region 面板过渡调用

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

    /// <summary>打开暂未迁移的关于面板。</summary>
    public void OnClickBtn_OpenAboutPanel()
    {
        AudioManager.Instance.PlaySound("button_click");
        if (aboutPanel != null)
            aboutPanel.SetActive(true);
    }

    /// <summary>关闭暂未迁移的关于面板。</summary>
    public void OnClickBtn_CloseAboutPanel()
    {
        AudioManager.Instance.PlaySound("button_click");
        if (aboutPanel != null)
            aboutPanel.SetActive(false);
    }

    /// <summary>打开教程第一页。</summary>
    public void OnClickBtn_OpenGuidePanel()
    {
        AudioManager.Instance.PlaySound("button_click");
        if (guidePanel01 != null)
            guidePanel01.SetActive(true);
        if (guidePanel02 != null)
            guidePanel02.SetActive(false);
    }

    /// <summary>从教程第一页切换到第二页。</summary>
    public void OnClickBtn_Guide1To2()
    {
        AudioManager.Instance.PlaySound("button_click");
        if (guidePanel01 != null)
            guidePanel01.SetActive(false);
        if (guidePanel02 != null)
            guidePanel02.SetActive(true);
    }

    /// <summary>关闭教程面板。</summary>
    public void OnClickBtn_CloseGuidePanel()
    {
        AudioManager.Instance.PlaySound("button_click");
        if (guidePanel01 != null)
            guidePanel01.SetActive(false);
        if (guidePanel02 != null)
            guidePanel02.SetActive(false);
    }

    /// <summary>退出应用程序。</summary>
    public void OnClickBtn_Quit()
    {
        AudioManager.Instance.PlaySound("button_click");
        Application.Quit();
    }

    #endregion
}
