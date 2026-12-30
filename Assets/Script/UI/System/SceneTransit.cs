using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class SceneTransit : MonoBehaviour
{
    [SerializeField] private Image actor, food;
    [SerializeField] private TMP_Text heading, tip;
    [SerializeField] private RectTransform[] dots;
    private static SceneTransit current;
    private static int lastPose = -1;
    private LoadingPose pose;
    private float elapsed;
    public static bool Busy => current;

    public static void Go(string target)
    {
        if (Busy) return;
        current = Instantiate(Resources.Load<SceneTransit>("UI/Loading"));
        DontDestroyOnLoad(current.gameObject);
        current.StartCoroutine(current.Cross(target));
    }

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
        // Finish asset requests first. A scene waiting at 90% blocks Unity's async queue.
        var op = SceneManager.LoadSceneAsync(target);
        op.allowSceneActivation = false;
        while (op.progress < .9f || elapsed < 1.35f) yield return null;
        Time.timeScale = 1;
        op.allowSceneActivation = true;
        yield return op;
        yield return null;
        while (group.alpha > 0)
        {
            group.alpha -= Time.unscaledDeltaTime * 4;
            yield return null;
        }
        Destroy(gameObject);
    }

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
}
