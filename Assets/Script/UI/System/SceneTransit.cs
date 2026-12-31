using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 场景加载界面
/// - 跨场景展示随机动作和提示并等待资源准备完成
/// </summary>
public sealed class SceneTransit : MonoBehaviour
{
    #region 配置与运行状态

    [Tooltip("加载内容单独渐变，避免和原场景的角色及文字重叠")]
    [SerializeField] private CanvasGroup content;
    [Tooltip("从后到前依次为身体、物品和握住物品的双手")]
    [SerializeField] private Image actor, food, hand;
    /// <summary>上一张已经提交给画布的动作帧，避免每帧重建布局。</summary>
    private int lastFrame = -1;
    [Tooltip("加载标题和提示文本")]
    [SerializeField] private TMP_Text heading, tip;
    [Tooltip("按跳动顺序排列的圆点")]
    [SerializeField] private RectTransform[] dots;
    /// <summary>当前的跨场景加载实例</summary>
    private static SceneTransit current;
    /// <summary>上次播放的动作编号，用于排除连续重复</summary>
    private static int lastPose = -1;
    /// <summary>独立抽取过渡动作和进食物品的随机源</summary>
    private static readonly System.Random random = new System.Random();
    /// <summary>下一次切换预取的单套动作和可选食物</summary>
    private static ResourceRequest pendingPose, pendingFood;
    /// <summary>正在播放的动作帧表</summary>
    private LoadingPose pose;
    /// <summary>动作计时，单位为秒</summary>
    private float elapsed;
    /// <summary>是否已有场景切换在进行</summary>
    public static bool Busy => current;
    /// <summary>背景仍被加载界面覆盖时延后主菜单演出</summary>
    public static bool Covering => current && !current.revealing;
    /// <summary>新场景完成首帧布局后开始揭开加载界面</summary>
    private bool revealing;

    #endregion

    #region 场景切换与动作播放

    /// <summary>提前只取下一次需要的动作和食物，重复进入暂停面板共用同一次抽取</summary>
    public static void Prewarm()
    {
        if (Busy || pendingPose != null) return;
        // 加载画面的装饰随机数不改变关卡补给和敌人的随机序列。
        int index = lastPose < 0 ? random.Next(6) : (lastPose + random.Next(1, 6)) % 6;
        lastPose = index;
        pendingPose = Resources.LoadAsync<LoadingPose>("Loading/" + index);
        if (index == 1)
        {
            string[] items = { "Golden_Apple", "cola", "sprite", "SleepingRedtea", "Shenbao" };
            pendingFood = Resources.LoadAsync<Sprite>("UI/Guide/ico_" + items[random.Next(items.Length)]);
        }
    }

    /// <summary>创建唯一加载界面并开始切换</summary>
    /// <param name="target">目标场景名称</param>
    public static void Go(string target) => Go(SceneContent.ForScene(target));

    /// <summary>用完整清单进入关卡，场景缺失时保持当前游戏可操作</summary>
    /// <param name="plan">目标清单</param>
    public static void Go(SceneContent plan)
    {
        if (plan == null || !Application.CanStreamedLevelBeLoaded(plan.Scene))
        {
            Debug.LogWarning("找不到目标场景 " + plan?.Scene);
            return;
        }
        if (Busy) return;
        Prewarm();
        current = Instantiate(Resources.Load<SceneTransit>("UI/Loading"));
        DontDestroyOnLoad(current.gameObject);
        current.StartCoroutine(current.Cross(plan));
    }

    /// <summary>抽取动作和提示，等待预热与场景加载后退场</summary>
    /// <param name="plan">资源清单</param>
    /// <returns>控制加载动画、预热和场景激活的迭代器</returns>
    private IEnumerator Cross(SceneContent plan)
    {
        var origin = GameProgress.Current;
        bool menu = plan.IsMenu;
        var group = GetComponent<CanvasGroup>();
        content.alpha = group.alpha = 0;
        Time.timeScale = 0;
        if (AudioManager.Instance) AudioManager.Instance.EndScene();
        heading.text = GameWords.Get(menu ? "toMenu" : "toGame");
        tip.text = GameWords.RandomTip();
        var manager = AddressableManager.GetOrCreate();
        var prepare = StartCoroutine(manager.PrepareScene(plan));
        // 直接调用 Go 或设备读取较慢时也不展示占位图。
        if (!pendingPose.isDone) yield return pendingPose;
        if (pendingFood != null && !pendingFood.isDone) yield return pendingFood;
        pose = pendingPose.asset as LoadingPose;
        food.sprite = pendingFood?.asset as Sprite;
        pendingPose = pendingFood = null;
        actor.enabled = pose;
        hand.enabled = food.enabled = false;
        lastFrame = -1;
        elapsed = 0;
        RenderFrame();
        Canvas.ForceUpdateCanvases();
        yield return Fade(group, true, .44f);
        float earliestExit = elapsed + 2f;
        yield return prepare;
        while (manager.Prepared != plan || !HasRoute(manager, plan))
        {
            tip.text = GameWords.Get(DisplayOptions.Mobile ? "loadFailedMobile" : "loadFailed");
            yield return null;
            while (!Input.GetMouseButtonDown(0) && !Input.GetKeyDown(KeyCode.Return)
                && !Input.GetKeyDown(KeyCode.Escape) && !(Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began))
                yield return null;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                plan = SceneContent.ForScene(SceneContent.Menu);
                heading.text = GameWords.Get("toMenu");
            }
            tip.text = GameWords.RandomTip();
            yield return manager.PrepareScene(plan);
        }
        // 场景加载到九成后会阻塞异步队列，因此先完成音频和动作预热。
        var op = SceneManager.LoadSceneAsync(plan.Scene);
        op.allowSceneActivation = false;
        while (op.progress < .9f || elapsed < earliestExit) yield return null;
        Time.timeScale = 1;
        manager.Activate(plan);
        op.allowSceneActivation = true;
        yield return op;
        yield return null;
        manager.ReleaseUnused();
        if (!plan.IsMenu && !plan.IsTutorial && origin == GameProgress.Current &&
            origin.Created && origin.Level != plan.Level)
        {
            var body = origin.Data;
            body.level = plan.Level;
            if (!origin.TrySave(origin.RevisionId, body)) Debug.LogWarning("关卡进度未保存");
        }
        // 激活场景可能引起长帧，按可见帧限步，避免一帧跳完整个淡出。
        Canvas.ForceUpdateCanvases();
        group.alpha = 1;
        yield return Fade(group, false, .56f);
        Destroy(gameObject);
    }

    /// <summary>正式关卡未配置出生点或出口时禁止卸载当前场景</summary>
    /// <param name="manager">完成预热的管理器</param>
    /// <param name="plan">将要切换的清单</param>
    /// <returns>是否满足本场景的装配条件</returns>
    private static bool HasRoute(AddressableManager manager, SceneContent plan)
    {
        if (plan.IsMenu || plan.IsTutorial) return true;
        return manager.TryGetCached<GameObject>(plan.Prefab, out var prefab)
            && prefab.TryGetComponent<LevelRoute>(out var route) && route.config && route.spawn && route.finish
            && route.finish.position.x > route.spawn.position.x;
    }

    /// <summary>使用不受暂停影响的计时淡入或淡出，限制长帧的透明度变化</summary>
    /// <param name="group">跨场景加载画布</param>
    /// <param name="show">为真时遮盖旧场景，否则揭开新场景</param>
    /// <param name="duration">渐变时长，单位为秒</param>
    /// <returns>每个渲染帧执行一步的渐变过程</returns>
    private IEnumerator Fade(CanvasGroup group, bool show, float duration)
    {
        float progress = 0;
        while (progress < 1)
        {
            yield return null;
            progress = Mathf.MoveTowards(progress, 1, Mathf.Min(.05f, Time.unscaledDeltaTime) / duration);
            // 背景完全盖住场景后才显出角色，退场时先收起角色再揭开目标场景。
            float amount = show ? progress : 1 - progress;
            group.alpha = Mathf.SmoothStep(0, 1, amount * 2);
            content.alpha = Mathf.SmoothStep(0, 1, amount * 2 - 1);
            if (!show && amount <= .5f) revealing = true;
        }
    }

    /// <summary>按独立计时推进过渡动画</summary>
    private void Update()
    {
        if (content.alpha <= 0) return;
        elapsed += Mathf.Min(.1f, Time.unscaledDeltaTime);
        RenderFrame();
    }

    /// <summary>首帧和后续各帧使用同一套动作、食物位置和圆点采样</summary>
    private void RenderFrame()
    {
        if (pose)
        {
            int frame = pose.FrameIndex(elapsed);
            if (frame != lastFrame)
            {
                lastFrame = frame;
                actor.sprite = pose.frames[frame];
                if (pose.meal != null && frame < pose.meal.Length)
                    ShowMeal(pose.meal[frame]);
            }
        }
        for (int i = 0; i < dots.Length; i++)
        {
            float hop = Mathf.Max(0, Mathf.Sin(elapsed * 7 - i * .85f));
            dots[i].anchoredPosition = new Vector2(24 * (i - 1), 10 * hop);
        }
    }

    /// <summary>按局内进食片段烘焙的同一帧摆放图标和双手，随主体等比缩放。</summary>
    /// <param name="frame">对应当前身体姿势的前景数据。</param>
    private void ShowMeal(LoadingPose.MealFrame frame)
    {
        hand.sprite = frame.hand;
        hand.enabled = frame.hand;
        food.enabled = food.sprite && frame.alpha > 0;
        if (!food.enabled) return;

        float width = actor.rectTransform.rect.width;
        food.rectTransform.anchoredPosition = frame.offset * width;
        food.rectTransform.sizeDelta = Vector2.one * (frame.size * width);
        food.rectTransform.localRotation = Quaternion.Euler(0, 0, frame.angle);
        food.color = new Color(1, 1, 1, frame.alpha);
    }

    #endregion
}
