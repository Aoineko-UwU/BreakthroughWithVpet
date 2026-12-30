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

    [Tooltip("桌宠图像与进食动作使用的物品图像")]
    [SerializeField] private Image actor, food;
    [Tooltip("加载标题和提示文本")]
    [SerializeField] private TMP_Text heading, tip;
    [Tooltip("按跳动顺序排列的圆点")]
    [SerializeField] private RectTransform[] dots;
    /// <summary>当前的跨场景加载实例</summary>
    private static SceneTransit current;
    /// <summary>上次播放的动作编号，用于排除连续重复</summary>
    private static int lastPose = -1;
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

    /// <summary>创建唯一加载界面并开始切换</summary>
    /// <param name="target">目标场景名称</param>
    public static void Go(string target)
    {
        if (Busy) return;
        current = Instantiate(Resources.Load<SceneTransit>("UI/Loading"));
        DontDestroyOnLoad(current.gameObject);
        current.StartCoroutine(current.Cross(target));
    }

    /// <summary>抽取动作和提示，等待预热与场景加载后退场</summary>
    /// <param name="target">目标场景名称</param>
    /// <returns>控制加载动画、预热和场景激活的迭代器</returns>
    private IEnumerator Cross(string target)
    {
        bool menu = target == "0_MainMenu";
        var group = GetComponent<CanvasGroup>();
        Time.timeScale = 0;
        if (AudioManager.Instance) AudioManager.Instance.EndScene();
        heading.text = GameWords.Get(menu ? "toMenu" : "toGame");
        tip.text = GameWords.RandomTip();
        int index = lastPose < 0 ? Random.Range(0, 6) : (lastPose + Random.Range(1, 6)) % 6;
        lastPose = index;
        // The small ribbon is the first-frame placeholder while the chosen atlas streams in.
        actor.enabled = true;
        actor.rectTransform.localScale = Vector3.one * .32f;
        food.enabled = false;
        var request = Resources.LoadAsync<LoadingPose>("Loading/" + index);
        var prepare = StartCoroutine(AddressableManager.GetOrCreate().PrepareScene(menu));
        for (group.alpha = 0; group.alpha < 1; group.alpha += Time.unscaledDeltaTime * 7)
            yield return null;

        yield return request;
        pose = request.asset as LoadingPose;
        if (pose)
        {
            actor.sprite = pose.Sample(0);
            actor.rectTransform.localScale = Vector3.one;
        }
        if (index == 1 && pose)
        {
            string[] items = { "Golden_Apple", "cola", "sprite", "SleepingRedtea", "Shenbao" };
            food.sprite = Resources.Load<Sprite>("UI/Guide/ico_" + items[Random.Range(0, items.Length)]);
            food.enabled = food.sprite;
        }
        elapsed = 0;
        yield return prepare;
        // 场景加载到九成后会阻塞异步队列，因此先完成音频和动作预热。
        var op = SceneManager.LoadSceneAsync(target);
        op.allowSceneActivation = false;
        while (op.progress < .9f || elapsed < 2f) yield return null;
        Time.timeScale = 1;
        op.allowSceneActivation = true;
        yield return op;
        yield return null;
        // 激活场景可能引起长帧，按可见帧限步，避免一帧跳完整个淡出。
        Canvas.ForceUpdateCanvases();
        group.alpha = 1;
        revealing = true;
        float fade = 0;
        while (fade < 1)
        {
            yield return null;
            fade = Mathf.MoveTowards(fade, 1, Mathf.Min(.05f, Time.unscaledDeltaTime) / .56f);
            group.alpha = 1 - Mathf.SmoothStep(0, 1, fade);
        }
        Destroy(gameObject);
    }

    /// <summary>按独立计时更新桌宠动作、食物和跳动圆点</summary>
    private void Update()
    {
        elapsed += Mathf.Min(.1f, Time.unscaledDeltaTime);
        if (pose) actor.sprite = pose.Sample(elapsed);
        if (food.enabled)
        {
            float t = elapsed % pose.duration;
            float bite = Mathf.Sin(t * Mathf.PI / .55f);
            food.color = new Color(1, 1, 1, 1 - Mathf.InverseLerp(1.6f, 1.8f, t));
            food.rectTransform.anchoredPosition = new Vector2(-4, Mathf.Lerp(44, 9, Mathf.Clamp01(t * 2.5f)) + 8 * bite);
            food.rectTransform.localScale = Vector3.one * (.87f - .22f * Mathf.Floor(t / .6f));
        }
        for (int i = 0; i < dots.Length; i++)
        {
            float hop = Mathf.Max(0, Mathf.Sin(elapsed * 7 - i * .85f));
            dots[i].anchoredPosition = new Vector2(24 * (i - 1), 10 * hop);
        }
    }

    #endregion
}
