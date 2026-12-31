using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 神秘猫的临时课堂
/// - 用镜头和场景接触推进教学，物品、战斗、爬梯与进食沿用游戏逻辑
/// </summary>
public sealed class TutorialDirector : MonoBehaviour
{
    #region 场景绑定

    [Tooltip("教学画布")] public TutorialHUD hud;
    [Tooltip("当前桌宠")] public VpetAction pet;
    [Tooltip("游戏主相机")] public Camera lens;
    [Tooltip("远景根节点")] public Transform background;
    [Tooltip("镜头缩放条")] public Slider zoom;
    [Tooltip("临时背包面板")] public GameObject bagPanel;
    [Tooltip("木桥、弹簧与头顶投喂点")] public Transform ramp, spring, feedPoint;
    [Tooltip("坡后青蛙的父节点，在接近时启用")] public GameObject frogGroup;
    [Tooltip("生命数值")] public TMPro.TMP_Text healthLabel;
    [Tooltip("教学用木头、金苹果和炸弹")] public ItemData log, apple, bomb;
    /// <summary>关卡物品栏</summary>
    private InventoryManager inventory;
    /// <summary>控制游戏进程和正式操作权限</summary>
    private GameManager game;
    /// <summary>桌宠刚体</summary>
    private Rigidbody2D body;
    /// <summary>角色生命值</summary>
    private VpetHealthSystem health;
    /// <summary>当前跟拍目标与平滑速度</summary>
    private Vector3 aim, velocity;
    /// <summary>期望正交半高</summary>
    private float size;
    /// <summary>跟拍、脚本冻结、手动暂停与自由操作分别管理</summary>
    private bool follow, frozen, paused, free;
    /// <summary>记录实际弹回次数，让镜头到位后至少看见一次弹回</summary>
    private int rebounds;
    /// <summary>第十四句结束后，等下一次落在桥头再冻结操作</summary>
    private bool finishBouncing, atBridge;
    /// <summary>已进入结算或失败界面</summary>
    public bool Ended { get; private set; }

    /// <summary>手动暂停优先于引导冻结，恢复时仍停在原操作</summary>
    /// <param name="value">是否打开暂停或手册</param>
    public void SetPaused(bool value)
    {
        paused = value;
        hud.CancelInput();
        if (DragController.Instance.isSelected) DragController.Instance.CancelSelection();
        hud.gameObject.SetActive(!paused && !free);
        Time.timeScale = paused || frozen ? 0 : 1;
    }

    /// <summary>结算时禁止继续拖动和补货</summary>
    public void StopLesson()
    {
        Ended = true;
        if (inventory) inventory.ReturnTutorialBag();
        game.isAllowPlayerControl = false;
        if (DragController.Instance.isSelected) DragController.Instance.CancelSelection();
        hud.gameObject.SetActive(false);
    }

    /// <summary>只冻结模拟时钟，保留教学画布的输入</summary>
    /// <param name="value">是否冻结</param>
    private void Freeze(bool value)
    {
        frozen = value;
        Time.timeScale = frozen || paused ? 0 : 1;
    }

    #endregion

    #region 课堂流程

    /// <summary>从近景到自由探索，用真实角色进度和输入决定切换时机</summary>
    /// <returns>完整的教学流程</returns>
    private IEnumerator Start()
    {
        game = GetComponent<GameManager>();
        inventory = GetComponent<InventoryManager>();
        body = pet.GetComponent<Rigidbody2D>();
        health = pet.GetComponent<VpetHealthSystem>();
        float normalDrag = body.drag;
        body.drag = 1.2f;
        health.OnHealthChanged += ShowHealth;
        ShowHealth(health.CurrentHealth, health.MaxHealth);
        aim = new Vector3(0, 1.1f, -10);
        size = 1.95f;
        lens.transform.position = aim;
        lens.orthographicSize = size;
        var manager = AddressableManager.GetOrCreate();
        // 直接在编辑器运行教学时，布景和脚下碰撞体也需等本地资源就绪。
        if (manager.Active == null)
        {
            Time.timeScale = 0;
            yield return manager.EnsureScene(TutorialProgress.SceneName);
            if (manager.Active == null)
            {
                SceneTransit.Go(TutorialProgress.SceneName);
                yield break;
            }
            Time.timeScale = 1;
        }
        var plan = manager.Active;
        if (manager.TryGetCached<Sprite>(plan.Background, out var lake))
            foreach (var shore in background.GetComponentsInChildren<SpriteRenderer>())
                if (shore.name == "Shore") shore.sprite = lake;
        if (manager.TryGetCached<GameObject>(plan.Prefab, out var grove)) Instantiate(grove);
        while (SceneTransit.Busy) yield return null;
        TutorialProgress.Mark(TutorialProgress.Visit);
        yield return new WaitForSeconds(.5f);
        size = 4.25f;
        aim = new Vector3(1.5f, 1.62f, -10);
        yield return new WaitForSeconds(1.95f);
        for (int i = 1; i <= 10; i++)
        {
            if (i == 5) size = 3.9f;
            if (i == 6) inventory.TryAddSpecificItem(log);
            if (i == 10) size = 4.25f;
            yield return hud.Say(i);
        }
        hud.Clear();
        pet.VpetStateSet(1);
        StartCoroutine(WatchSpring());
        while (lens.WorldToViewportPoint(pet.transform.position).x < 1.06f) yield return null;
        yield return hud.Say(11);
        yield return hud.Say(12);
        hud.Clear();

        Vector3 origin = lens.transform.position;
        for (float t = 0; t < 3; t += Time.deltaTime)
        {
            aim = Vector3.Lerp(origin, WallView(), Mathf.SmoothStep(0, 1, t / 3));
            lens.transform.position = aim;
            yield return null;
        }
        aim = WallView();
        int seen = rebounds;
        while (rebounds == seen) yield return null;
        yield return hud.Say(13);
        yield return hud.Say(14);
        finishBouncing = true;
        while (!atBridge || paused) yield return null;
        hud.Clear();
        Freeze(true);
        yield return hud.Practice(log, ramp, true);
        inventory.RemoveAt(0);
        spring.gameObject.SetActive(false);
        ramp.gameObject.SetActive(true);
        Freeze(false);
        follow = true;
        pet.VpetStateSet(1);
        for (int i = 15; i <= 17; i++) yield return hud.Say(i);
        while (body.position.x < ramp.position.x + 6) yield return null;
        pet.VpetStateSet(0);
        body.velocity = Vector2.zero;
        health.TakeDamage(new DamageInfo(health.MaxHealth / 2, DamageSourceType.Unknown, body.position, Vector2.zero));
        yield return hud.Strike(pet.transform.position + Vector3.up * .82f);
        for (int i = 18; i <= 20; i++) yield return hud.Say(i);
        inventory.TryAddSpecificItem(apple);
        Freeze(true);
        yield return hud.Practice(apple, feedPoint);
        inventory.RemoveAt(0);
        Freeze(false);
        yield return Feed();
        yield return hud.Say(21);
        yield return hud.Say(22);

        Freeze(true);
        yield return hud.Present(false);
        bagPanel.SetActive(true);
        inventory.EquipBag();
        inventory.TryAddSpecificItem(bomb);
        yield return hud.Practice(bomb, null);
        inventory.Move(0, inventory.totalSlotCount);
        Freeze(false);
        yield return hud.Say(23);
        hud.Clear();
        hud.gameObject.SetActive(false);
        free = true;
        game.isAllowPlayerControl = true;
        while (!Ended && body.position.x < 52) yield return null;
        if (Ended) yield break;
        frogGroup.SetActive(true);
        while (!Ended && body.position.x < game.CurrentMapConfig.progressEndX)
        {
            // 梯子上恢复原有攀爬力，离开平台后保留原飘飞手感。
            if (body.position.x > 76) body.drag = normalDrag;
            yield return null;
        }
        if (Ended || health.isVpetDead) yield break;
        StopLesson();
        body.velocity = Vector2.zero;
        SceneTransit.Prewarm();
        pet.VpetWin();
        TutorialProgress.Mark(TutorialProgress.Finish);
        yield return new WaitForSeconds(.8f);
        hud.gameObject.SetActive(true);
        bagPanel.SetActive(false);
        Freeze(true);
        yield return hud.Present(true);
        SceneTransit.Go("0_MainMenu");
    }

    /// <summary>金苹果使用实际掉落和进食。意外离开接触区域后重新投放同一份教具</summary>
    /// <returns>等待进食效果结算</returns>
    private IEnumerator Feed()
    {
        float before = health.CurrentHealth;
        while (health.CurrentHealth <= before)
        {
            var food = Instantiate(apple.prefab, feedPoint.position, Quaternion.identity);
            food.transform.localScale = Vector3.one * apple.entityScale;
            while (food || !pet.isAllowEat) yield return null;
        }
    }

    /// <summary>以墙面和木桥位置确定练习时的固定构图</summary>
    /// <returns>相机世界坐标</returns>
    private Vector3 WallView() => new Vector3(ramp.position.x - 1.25f, 1.7f, -10);

    /// <summary>出发后独立监测弹簧，不受镜头和台词进度影响</summary>
    /// <returns>在物理帧内重复处理接触，直到可以开始搭桥练习</returns>
    private IEnumerator WatchSpring()
    {
        var fixedStep = new WaitForFixedUpdate();
        while (true)
        {
            while (body.position.x < spring.position.x - .72f) yield return fixedStep;
            yield return Bounce();
            rebounds++;
            if (finishBouncing)
            {
                atBridge = true;
                yield break;
            }
            pet.VpetStateSet(1);
        }
    }

    /// <summary>将桌宠从墙面弹到桥头，弹回期间不再响应接触</summary>
    /// <returns>一次完整的接触和弹回</returns>
    private IEnumerator Bounce()
    {
        pet.VpetStateSet(0);
        body.velocity = Vector2.zero;
        Vector2 start = body.position;
        Vector3 scale = spring.localScale;
        AudioManager.Instance.PlaySound("place_confirm");
        float t = 0;
        var fixedStep = new WaitForFixedUpdate();
        while (t < 1)
        {
            yield return fixedStep;
            t = Mathf.Min(1, t + Time.fixedDeltaTime / .82f);
            spring.localScale = new Vector3(scale.x, scale.y * (1 - .55f * Mathf.Sin(Mathf.Min(1, t * 4) * Mathf.PI)), scale.z);
            float x = Mathf.Lerp(start.x, ramp.position.x - 4.3f, 1 - (1 - t) * (1 - t));
            body.MovePosition(new Vector2(x, start.y + Mathf.Sin(t * Mathf.PI) * .15f));
        }
        body.velocity = Vector2.zero;
    }

    #endregion

    #region 镜头与远景

    /// <summary>用数值显示雷击和治疗的结果</summary>
    /// <param name="current">当前生命</param>
    /// <param name="max">生命上限</param>
    private void ShowHealth(float current, float max)
    {
        healthLabel.SetText("{0}/{1}", current, max);
    }

    /// <summary>离开关卡时断开界面回调</summary>
    private void OnDestroy()
    {
        if (health) health.OnHealthChanged -= ShowHealth;
    }


    /// <summary>跟踪桌宠，缩放范围同时受滑条和键盘控制</summary>
    private void LateUpdate()
    {
        if (!body || paused || frozen) return;
        if (free && !Ended)
        {
            float change = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
            zoom.value += change * 3 * Time.deltaTime;
            size = Mathf.Lerp(6, 3, zoom.normalizedValue);
        }
        if (follow)
        {
            Vector3 target = pet.transform.position;
            aim = new Vector3(target.x + 1.65f, target.y + size * .18f, -10);
        }
        lens.transform.position = Vector3.SmoothDamp(lens.transform.position, aim, ref velocity, .26f);
        lens.orthographicSize = Mathf.Lerp(lens.orthographicSize, size, 1 - Mathf.Exp(-3.4f * Time.deltaTime));
        var p = lens.transform.position;
        background.position = new Vector3(p.x * .94f, p.y - lens.orthographicSize * .05f, 0);
        background.localScale = Vector3.one * lens.orthographicSize;
    }

    #endregion
}
