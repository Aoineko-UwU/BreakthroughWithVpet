using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 神秘猫的教学画面
/// - 将世界目标投影到安全区，在冻结时间时接收单指操作与对白确认
/// </summary>
public sealed class TutorialHUD : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
{
    #region 演出绑定

    [Tooltip("分镜导出的对白和提示")] public TextAsset script;
    [Tooltip("对白框、引导条和奖励卡")] public RectTransform dialogue, instruction, card;
    [Tooltip("对话人、正文、继续和操作提示")] public TMP_Text speaker, body, more, hint;
    [Tooltip("奖励与结算共用的标题、说明和确认文案")] public TMP_Text title, detail, accept;
    [Tooltip("插画、预览和世界落点")] public Image illustration, ghost, target;
    [Tooltip("轮廓、投喂圈、木桥和背包、神秘猫的图像")] public Sprite outline, ring, bridge, pack, cat;
    [Tooltip("对话框里的神秘猫")] public Image portrait;
    [Tooltip("开心、惊讶、无奈与困倦")] public Sprite catJoy, catShock, catWry, catSleep;
    [Tooltip("聚焦遮罩，顺序为左、右、下、上")] public RectTransform[] shades;
    [Tooltip("高亮描边、旋转、取消和指示箭头")] public RectTransform border, rotate, cancel, arrow;
    [Tooltip("闪电和瞬时亮度遮罩")] public Image bolt, flash;
    [Tooltip("场景中的道具栏、图鉴、镜头、暂停键")] public RectTransform toolbar, book, zoom, pause;
    [Tooltip("第一个道具格和临时背包")] public RectTransform slot, bag;
    /// <summary>当前步骤对应的物品，空闲时不处理投放</summary>
    private ItemData tool;
    /// <summary>遮罩的透明区域</summary>
    private RectTransform focus;
    /// <summary>基于屏幕投影持续追踪的落点</summary>
    private Transform destination;
    /// <summary>当前输入手指，操作编号及确认后的推进标志</summary>
    private int pointer, pressFrame, readyFrame;
    /// <summary>单指按下、拖动、操作选择、投放成功与对话推进状态</summary>
    private bool pressed, moved, selected, rotated, success, advance, fromSlot;
    /// <summary>记录预览所用的屏幕位置</summary>
    private Vector2 cursor;
    /// <summary>对白及平台提示表</summary>
    private TutorialScript words;
    /// <summary>安全区中的画布坐标系</summary>
    private RectTransform Root => (RectTransform)transform;
    /// <summary>三个操作共享同一入口，背包步骤没有世界落点</summary>
    private bool Storing => tool && !destination;
    /// <summary>木桥需要先调整角度</summary>
    private bool Building => tool && destination && target.sprite == outline;

    /// <summary>初始化与分镜同源的运行数据，等待演出开始</summary>
    private void Awake()
    {
        words = JsonUtility.FromJson<TutorialScript>(script.text);
        speaker.text = words.speaker;
        more.text = words.Hint("continue");
        rotate.GetComponentInChildren<TMP_Text>(true).text = words.Hint("rotate");
        cancel.GetComponentInChildren<TMP_Text>(true).text = words.Hint("cancel");
        Clear();
    }

    /// <summary>退出当前交互并隐藏演出，不影响真实道具</summary>
    public void Clear()
    {
        focus = null;
        tool = null;
        destination = null;
        CancelInput();
        dialogue.gameObject.SetActive(false);
        card.parent.gameObject.SetActive(false);
        instruction.gameObject.SetActive(false);
        bolt.enabled = flash.enabled = target.enabled = false;
        border.gameObject.SetActive(false);
        foreach (var panel in shades) panel.gameObject.SetActive(false);
    }

    /// <summary>中断手势，切回前台后必须重新按下</summary>
    public void CancelInput()
    {
        pressed = selected = moved = rotated = fromSlot = advance = false;
        ghost.enabled = false;
        rotate.gameObject.SetActive(false);
        cancel.gameObject.SetActive(false);
        arrow.gameObject.SetActive(false);
        if (tool) ShowHint();
    }

    /// <summary>后台切换清除悬空触点</summary>
    /// <param name="active">是否回到前台</param>
    private void OnApplicationFocus(bool active)
    {
        if (!active) CancelInput();
    }

    #endregion

    #region 打字、发奖与雷击

    /// <summary>打字声沿固定的音色顺序轮换，不改变关卡随机数。</summary>
    private static readonly string[] TypeSounds =
    {
        "ui_type_01", "ui_type_02", "ui_type_01", "ui_type_03", "ui_type_02", "ui_type_03"
    };

    /// <summary>按对白选择表情，兼容未填写表情的旧剧本</summary>
    /// <param name="expression">剧本中的表情名</param>
    /// <returns>当前表情或默认头像</returns>
    private Sprite Expression(string expression) => expression switch
    {
        "joy" => catJoy,
        "shock" => catShock,
        "wry" => catWry,
        "sleep" => catSleep,
        _ => cat
    };

    /// <summary>展示一行对白，打字完成后才计算自动等待时间</summary>
    /// <param name="index">从一开始的分镜行号</param>
    /// <returns>等候点击或自动翻页</returns>
    public IEnumerator Say(int index)
    {
        var line = words.lines[index - 1];
        portrait.sprite = Expression(line.expression);
        focus = line.focus switch { "toolbar" => toolbar, "catalog" => book, "zoom" => zoom, _ => null };
        dialogue.gameObject.SetActive(true);
        more.gameObject.SetActive(false);
        body.text = line.text;
        body.maxVisibleCharacters = 0;
        advance = false;
        AudioManager.Instance.PlaySound(index % 3 == 1 ? "cat02" : "cat01");
        // 让句首提示先响完。随后每两三个字响一次，长帧只处理本帧最后显示的字。
        int tone = (index - 1) % TypeSounds.Length;
        int nextCharacter = 5;
        float nextSound = .24f;
        float elapsed = 0;
        while (body.maxVisibleCharacters < line.text.Length)
        {
            yield return null;
            if (!isActiveAndEnabled) continue;
            elapsed += Time.unscaledDeltaTime;
            int visible = Mathf.Min(line.text.Length, Mathf.FloorToInt(elapsed * Mathf.Max(1, words.charactersPerSecond)));
            if (visible <= body.maxVisibleCharacters) continue;
            body.maxVisibleCharacters = visible;
            if (visible < nextCharacter || elapsed < nextSound || !char.IsLetterOrDigit(line.text[visible - 1])) continue;
            AudioManager.Instance.PlaySound(TypeSounds[tone]);
            nextCharacter = visible + (tone % 3 == 2 ? 3 : 2);
            nextSound = elapsed + .10f;
            tone = (tone + 1) % TypeSounds.Length;
        }
        if (line.holdSeconds > 0) yield return new WaitForSeconds(line.holdSeconds);
        else
        {
            more.gameObject.SetActive(true);
            yield return Confirm();
        }
    }

    /// <summary>忽略上一操作的按下和松手</summary>
    /// <returns>新点击完成</returns>
    private IEnumerator Confirm()
    {
        readyFrame = Time.frameCount;
        advance = false;
        while (!advance || !isActiveAndEnabled) yield return null;
        advance = false;
    }

    /// <summary>发放临时饰品或展示教学结算</summary>
    /// <param name="finished">已到终点时收起背包并展示回营地提示</param>
    /// <returns>卡片弹出并等待玩家确认</returns>
    public IEnumerator Present(bool finished)
    {
        Clear();
        card.parent.gameObject.SetActive(true);
        AudioManager.Instance.PlaySound("ui_card");
        title.text = words.Hint(finished ? "finish" : "reward");
        detail.text = finished ? words.Hint("back") : words.Hint("bag") + "\n" + words.Hint("bagHint");
        accept.text = words.Hint("continue");
        illustration.sprite = finished ? catJoy : pack;
        for (float t = 0; t < 1; )
        {
            if (isActiveAndEnabled) t += Time.unscaledDeltaTime * 3.5f;
            card.localScale = Vector3.one * (1 - .15f * Mathf.Pow(1 - Mathf.Clamp01(t), 3));
            yield return null;
        }
        yield return Confirm();
        Clear();
    }

    /// <summary>播放一次短促的闪电效果</summary>
    /// <param name="head">角色头顶的世界坐标</param>
    /// <returns>亮度回落的过程</returns>
    public IEnumerator Strike(Vector3 head)
    {
        Clear();
        bolt.rectTransform.anchoredPosition = Project(head) + Vector2.up * 178;
        bolt.enabled = flash.enabled = true;
        for (float t = 0; t < .4f; t += Time.deltaTime)
        {
            bolt.enabled = t < .21f;
            flash.color = new Color(1, .91f, .76f, Mathf.Max(0, .5f - t * 1.9f));
            yield return null;
        }
        Clear();
    }

    #endregion

    #region 投放与收纳

    /// <summary>限定当前操作目标，等待一次正确放置</summary>
    /// <param name="item">第一格的教具</param>
    /// <param name="anchor">世界落点，收纳时留空</param>
    /// <param name="ramp">是否为搭桥练习</param>
    /// <returns>成功或继续等待重试</returns>
    public IEnumerator Practice(ItemData item, Transform anchor, bool ramp = false)
    {
        Clear();
        success = false;
        tool = item;
        destination = anchor;
        target.sprite = ramp ? outline : ring;
        target.enabled = anchor;
        target.rectTransform.localRotation = Quaternion.Euler(0, 0, ramp ? 15 : 0);
        ghost.sprite = ramp ? bridge : item.icon;
        instruction.gameObject.SetActive(true);
        ShowHint();
        while (!success || !isActiveAndEnabled) yield return null;
        AudioManager.Instance.PlaySound(Storing ? "pickItem" : "place_confirm");
        Clear();
    }

    /// <summary>更新当前可用入口和操作提醒</summary>
    private void ShowHint()
    {
        string key = Storing ? "storeBomb" : Building ?
            (!selected ? "selectLog" : !rotated ? "rotateLog" : "placeLog") :
            selected ? "placeApple" : "selectApple";
        hint.text = words.Hint(key);
        rotate.gameObject.SetActive(Building && selected);
        cancel.gameObject.SetActive(!Storing && selected);
        ghost.enabled = selected;
        ghost.rectTransform.localRotation = Quaternion.Euler(0, 0, rotated ? 15 : 0);
        arrow.gameObject.SetActive(true);
    }

    /// <summary>触屏系统打断手势时保留道具</summary>
    /// <param name="suspended">应用是否挂起</param>
    private void OnApplicationPause(bool suspended)
    {
        if (suspended) CancelInput();
    }

    /// <summary>按下只记录来源，第二根手指不能提交</summary>
    /// <param name="data">触点</param>
    public void OnPointerDown(PointerEventData data)
    {
        if (SceneTransit.Busy || pressed || data.button != PointerEventData.InputButton.Left || !GameViewport.Contains(data.position)) return;
        pointer = data.pointerId;
        pressFrame = Time.frameCount;
        pressed = true;
        moved = false;
        cursor = data.position;
        fromSlot = tool && Hit(slot, cursor);
        if (fromSlot && !selected)
        {
            selected = true;
            AudioManager.Instance.PlaySound("slot_select");
            ShowHint();
        }
    }

    /// <summary>记录拖动状态以区分单击与拖入背包</summary>
    /// <param name="data">触点</param>
    public void OnDrag(PointerEventData data)
    {
        if (pressed && pointer == data.pointerId)
        {
            moved = true;
            cursor = data.position;
        }
    }

    /// <summary>校验触摸取消、有效区域、操作顺序和吸附范围</summary>
    /// <param name="data">最后一次落点</param>
    public void OnPointerUp(PointerEventData data)
    {
        if (!pressed || data.pointerId != pointer || SceneTransit.Busy) return;
        pressed = false;
        cursor = data.position;
        for (int i = 0; i < Input.touchCount; i++)
            if (Input.GetTouch(i).fingerId == pointer && Input.GetTouch(i).phase == TouchPhase.Canceled)
            { CancelInput(); return; }
        if (!GameViewport.Contains(cursor)) { CancelInput(); return; }
        if (!moved && Hit(pause, cursor) && !card.parent.gameObject.activeSelf)
        {
            GameManager.Instance.OnClickBtn_Pause();
            return;
        }
        if (!tool)
        {
            if (pressFrame > readyFrame && !moved) advance = true;
            return;
        }
        if (!selected) return;
        if (Storing)
        {
            success = moved && fromSlot && Hit(bag, cursor);
            if (!success) CancelInput();
            return;
        }
        if (Hit(cancel, cursor)) { CancelSelection(); return; }
        if (Building && Hit(rotate, cursor)) { Turn(); return; }
        if (Hit(slot, cursor) || (fromSlot && !moved)) return;
        if (Building && !rotated) { ShowHint(); return; }
        Vector2 difference = Local(cursor) - Project(destination.position);
        success = Building ? Mathf.Abs(difference.x) < 115 && Mathf.Abs(difference.y) < 68 :
            difference.sqrMagnitude < 58 * 58;
        if (!success)
        {
            AudioManager.Instance.PlaySound("place_forbid");
            hint.text = words.Hint("invalid");
        }
    }

    /// <summary>玩家主动取消已选道具时给出声音反馈，系统中断则静默清理。</summary>
    private void CancelSelection()
    {
        if (selected) AudioManager.Instance.PlaySound("slot_cancel");
        CancelInput();
    }

    /// <summary>斜坡练习只需旋转一格</summary>
    private void Turn()
    {
        if (!rotated) AudioManager.Instance.PlaySound("slot_select");
        rotated = true;
        ShowHint();
    }

    #endregion

    #region 安全区投影

    /// <summary>将屏幕像素转换为当前安全区的本地坐标</summary>
    /// <param name="screen">像素位置</param>
    /// <returns>本地坐标</returns>
    private Vector2 Local(Vector2 screen)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, screen, null, out var point);
        return point;
    }

    /// <summary>把世界中的物体投影到引导画布</summary>
    /// <param name="world">场景位置</param>
    /// <returns>本地坐标</returns>
    private Vector2 Project(Vector3 world) => Local(Camera.main.WorldToScreenPoint(world));

    /// <summary>测试屏幕上的实际控件矩形</summary>
    /// <param name="rect">目标控件</param>
    /// <param name="point">输入位置</param>
    /// <returns>是否落在控件上</returns>
    private static bool Hit(RectTransform rect, Vector2 point) =>
        rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, point);

    /// <summary>随窗口缩放和相机移动刷新高亮及道具预览</summary>
    private void LateUpdate()
    {
        border.gameObject.SetActive(focus);
        foreach (var shade in shades) shade.gameObject.SetActive(focus);
        if (focus)
        {
            Bounds b = RectTransformUtility.CalculateRelativeRectTransformBounds(Root, focus);
            Vector2 half = (Vector2)b.extents + Vector2.one * 6;
            border.anchoredPosition = b.center;
            border.sizeDelta = half * 2;
            float x = b.center.x, y = b.center.y;
            SetShade(0, x - half.x - 1200, 0, 2400, 2400);
            SetShade(1, x + half.x + 1200, 0, 2400, 2400);
            SetShade(2, x, y - half.y - 1200, half.x * 2, 2400);
            SetShade(3, x, y + half.y + 1200, half.x * 2, 2400);
        }
        if (!tool) return;
        if (Input.GetMouseButtonDown(1)) CancelSelection();
        if (selected && Building && Input.mouseScrollDelta.y > 0) Turn();
        if (!DisplayOptions.Mobile && !pressed) cursor = Input.mousePosition;
        ghost.rectTransform.anchoredPosition = Local(cursor);
        ghost.enabled = selected && (moved || !DisplayOptions.Mobile) && !Hit(slot, cursor) && !Hit(rotate, cursor) && !Hit(cancel, cursor);
        var size = new Vector2(70, 70);
        if (destination)
        {
            target.rectTransform.anchoredPosition = Project(destination.position);
            float width = (Project(destination.position + Vector3.right * 6.35f) - Project(destination.position)).magnitude;
            if (Building) size = new Vector2(width, width * .1f);
            target.rectTransform.sizeDelta = Building ? size : new Vector2(108, 108);
        }
        ghost.rectTransform.sizeDelta = size;
        RectTransform guide = !selected ? slot : Storing ? bag : Building && !rotated ? rotate : target.rectTransform;
        bool top = guide == slot || guide == bag || guide == rotate;
        Vector2 center = Root.InverseTransformPoint(guide.position);
        arrow.anchoredPosition = center + Vector2.up * ((top ? -1 : 1) *
            (guide.rect.height / 2 + 24 + Mathf.Sin(Time.unscaledTime * 5) * 5));
        arrow.localEulerAngles = new Vector3(0, 0, top ? 90 : -90);
    }

    /// <summary>用四个矩形围出控件，无需额外模板缓冲</summary>
    /// <param name="index">遮罩编号</param>
    /// <param name="x">中心横坐标</param>
    /// <param name="y">中心纵坐标</param>
    /// <param name="width">宽度</param>
    /// <param name="height">高度</param>
    private void SetShade(int index, float x, float y, float width, float height)
    {
        shades[index].anchoredPosition = new Vector2(x, y);
        shades[index].sizeDelta = new Vector2(width, height);
    }

    #endregion
}
