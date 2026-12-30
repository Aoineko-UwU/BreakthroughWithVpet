using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

/// <summary>
/// 营地梦话框
/// - 每次进入营地单独计数，普通对白不连续重复，第十次专用句不参与抽取。
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public sealed class CampSpeech : MonoBehaviour
{
    #region 对话数据与运行状态

    /// <summary>
    /// 营地对白表
    /// - 由 JSON 提供普通句和专用句。
    /// </summary>
    [Serializable]
    private sealed class Bank
    {
        /// <summary>可重复抽取的普通句</summary>
        public string[] lines = null;
        /// <summary>仅第十次点击可用</summary>
        public string tenth = null;
    }

    [Tooltip("营地对白 JSON 文件")]
    [SerializeField] private TextAsset source;
    [Tooltip("气泡文字")]
    [SerializeField] private TMP_Text label;
    [Tooltip("可镜像的气泡尾角")]
    [SerializeField] private RectTransform tail;
    /// <summary>本次菜单的对白表</summary>
    private Bank bank;
    /// <summary>淡入淡出与输入穿透控制</summary>
    private CanvasGroup group;
    /// <summary>当前气泡演出</summary>
    private Sequence motion;
    /// <summary>本次菜单的累计点击次数</summary>
    private int clicks;
    /// <summary>上一次普通句的索引</summary>
    private int previous = -1;
    /// <summary>独立抽取对白，避免消耗关卡随机序列</summary>
    private readonly System.Random random = new();

    #endregion

    #region 定位与演出

    /// <summary>读取本地对白表并让气泡始终不拦截指针。</summary>
    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.blocksRaycasts = group.interactable = false;
        group.alpha = 0;
        bank = JsonUtility.FromJson<Bank>(source.text);
    }

    /// <summary>选一句梦话，在角色上方随机选择尾角、距离和轻微倾斜角度。</summary>
    /// <param name="screenPoint">相机投影得到的角色中心，单位为屏幕像素</param>
    public void Show(Vector2 screenPoint)
    {
        if (bank.lines == null || bank.lines.Length == 0) return;
        Hide();
        bool special = ++clicks == 10;
        if (!special)
        {
            int count = bank.lines.Length;
            previous = previous < 0 ? random.Next(count) : (previous + 1 + random.Next(count - 1)) % count;
        }
        label.text = special ? bank.tenth : bank.lines[previous];
        label.color = special ? new Color32(255, 160, 170, 255) : new Color32(255, 246, 235, 255);
        var rect = (RectTransform)transform;
        var parent = (RectTransform)rect.parent;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, null, out var origin);
        int side = random.Next(2) == 0 ? -1 : 1;
        float width = Mathf.Clamp(label.GetPreferredValues(label.text).x + 52, 162, 688);
        float height = Mathf.Max(80, label.GetPreferredValues(label.text, width - 44, 800).y + 32);
        rect.sizeDelta = new Vector2(width, height);
        tail.anchoredPosition = new Vector2(-side * (width * .5f - 45), -10);
        tail.localScale = new Vector3(side, 1, 1);
        float x = origin.x + 70 + side * (width * .5f - 45 + random.Next(-18, 19));
        float edge = parent.rect.width * .5f - width * .5f - 30;
        var at = new Vector2(Mathf.Clamp(x, -edge, edge), origin.y + height * .5f + random.Next(36, 61));
        rect.localRotation = Quaternion.Euler(0, 0, random.Next(-23, 24) * .1f);
        rect.anchoredPosition = at - Vector2.up * 16;
        rect.localScale = Vector3.one * .94f;
        motion = DOTween.Sequence().SetUpdate(true);
        motion.Append(group.DOFade(1, .12f)).Join(rect.DOAnchorPos(at, .19f).SetEase(Ease.OutQuad))
            .Join(rect.DOScale(1, .21f).SetEase(Ease.OutBack, 1.1f))
            .AppendInterval(Mathf.Clamp(label.text.Length * .113f, 1.5f, 3.8f))
            .Append(group.DOFade(0, .23f)).Join(rect.DOAnchorPos(at + Vector2.up * 15, .23f))
            .OnKill(() => motion = null);
    }

    /// <summary>中止上一条演出，保留当前菜单的点击次数。</summary>
    public void Hide()
    {
        motion?.Kill();
        if (group) group.alpha = 0;
    }

    /// <summary>离开页面时停止未完成的演出。</summary>
    private void OnDisable() => Hide();

    #endregion
}
