using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 桌宠进食状态
/// - 管理进食表现、食物效果分派、增益提示和随机瞬移。
/// </summary>
public sealed class VpetState_Eat : VpetStateBase
{
    /// <summary>主体、食物与手部共用同一条进食动画。</summary>
    private readonly Animator animator;
    /// <summary>当前一餐，退出状态后立即清空，防止跨状态结算。</summary>
    private ItemData meal;
    /// <summary>区分尚未消费的触发器与已经播完的进食动作。</summary>
    private bool playing;
    /// <summary>首口咬下时只播放一次进食音效。</summary>
    private bool bitten;
    /// <summary>主体动画器中的进食状态。</summary>
    private static readonly int EatState = Animator.StringToHash("eat");

    /// <summary>用于显示当前食物图标的渲染器。</summary>
    private readonly SpriteRenderer eatenItemSprite;

    /// <summary>负责生命恢复与受伤处理的生命系统。</summary>
    private readonly VpetHealthSystem health;

    /// <summary>负责限时增益倍率的效果对象。</summary>
    private readonly VpetEffect effect;

    /// <summary>负责瞬移落点查询的环境探测器。</summary>
    private readonly VpetEnvironmentSensor environmentSensor;

    /// <summary>负责执行瞬移位置修改的刚体运动对象。</summary>
    private readonly VpetRigMotion rigMotion;

    /// <summary>桌宠世界位置，用于生成特效和计算瞬移候选点。</summary>
    private readonly Transform ownerTransform;

    /// <summary>进食后的状态切换请求。</summary>
    private readonly Action<VpetState> requestState;

    /// <summary>停止当前飘飞流程的回调。</summary>
    private readonly Action stopFallingIfNeeded;

    /// <summary>启动睡眠流程的回调。</summary>
    private readonly Action beginSleep;

    /// <summary>读取当前进食权限的回调。</summary>
    private readonly Func<bool> canEat;

    /// <summary>修改当前进食权限的回调。</summary>
    private readonly Action<bool> setAllowEat;

    /// <summary>提示文本预制体。</summary>
    private readonly GameObject textPrefab;

    /// <summary>提示文本的父级画布。</summary>
    private readonly GameObject figureCanvas;

    /// <summary>速度增益粒子预制体。</summary>
    private readonly GameObject speedUpParticle;

    /// <summary>攻击增益粒子预制体。</summary>
    private readonly GameObject attackUpParticle;

    /// <summary>一拳粒子预制体。</summary>
    private readonly GameObject onePunchEffect;

    /// <summary>瞬间爆炸食物使用的炸弹预制体。</summary>
    private readonly GameObject bombPrefab;

    /// <summary>同类效果刷新前回收旧的跟随粒子</summary>
    private GameObject speedParticle, attackParticle;

    /// <summary>随机瞬移最大查找次数。</summary>
    private const int MaxTeleportSearchAttempts = 10;

    #region 初始化与状态行为

    /// <summary>创建不绑定外部依赖的进食状态占位处理器。</summary>
    public VpetState_Eat() : base(VpetState.Eat)
    {
    }

    /// <summary>
    /// 创建进食状态处理器并注入食物效果所需依赖。
    /// </summary>
    /// <param name="animator">桌宠主体动画器。</param>
    /// <param name="eatenItemSprite">被食用物品图标渲染器。</param>
    /// <param name="health">桌宠生命系统。</param>
    /// <param name="effect">桌宠效果对象。</param>
    /// <param name="environmentSensor">瞬移落点探测器。</param>
    /// <param name="rigMotion">瞬移位置操作对象。</param>
    /// <param name="ownerTransform">桌宠主体的世界变换。</param>
    /// <param name="requestState">请求状态机切换状态的回调。</param>
    /// <param name="stopFallingIfNeeded">停止飘飞流程的回调。</param>
    /// <param name="beginSleep">启动睡眠流程的回调。</param>
    /// <param name="canEat">读取进食权限的回调。</param>
    /// <param name="setAllowEat">修改进食权限的回调。</param>
    /// <param name="textPrefab">提示文本预制体。</param>
    /// <param name="figureCanvas">提示文本父级画布。</param>
    /// <param name="speedUpParticle">速度增益粒子预制体。</param>
    /// <param name="attackUpParticle">攻击增益粒子预制体。</param>
    /// <param name="onePunchEffect">一拳粒子预制体。</param>
    /// <param name="bombPrefab">瞬间爆炸使用的炸弹预制体。</param>
    public VpetState_Eat(
        Animator animator,
        SpriteRenderer eatenItemSprite,
        VpetHealthSystem health,
        VpetEffect effect,
        VpetEnvironmentSensor environmentSensor,
        VpetRigMotion rigMotion,
        Transform ownerTransform,
        Action<VpetState> requestState,
        Action stopFallingIfNeeded,
        Action beginSleep,
        Func<bool> canEat,
        Action<bool> setAllowEat,
        GameObject textPrefab,
        GameObject figureCanvas,
        GameObject speedUpParticle,
        GameObject attackUpParticle,
        GameObject onePunchEffect,
        GameObject bombPrefab) : base(VpetState.Eat)
    {
        this.animator = animator;
        this.eatenItemSprite = eatenItemSprite;
        this.health = health;
        this.effect = effect;
        this.environmentSensor = environmentSensor;
        this.rigMotion = rigMotion;
        this.ownerTransform = ownerTransform;
        this.requestState = requestState;
        this.stopFallingIfNeeded = stopFallingIfNeeded;
        this.beginSleep = beginSleep;
        this.canEat = canEat;
        this.setAllowEat = setAllowEat;
        this.textPrefab = textPrefab;
        this.figureCanvas = figureCanvas;
        this.speedUpParticle = speedUpParticle;
        this.attackUpParticle = attackUpParticle;
        this.onePunchEffect = onePunchEffect;
        this.bombPrefab = bombPrefab;
    }

    /// <summary>
    /// 在桌宠存活且允许进食时，将道具图标交给进食动作。
    /// </summary>
    /// <param name="item">待食用的物品数据；为空时不启动流程。</param>
    public void TryEat(ItemData item)
    {
        if (health == null || health.isVpetDead || item == null || !canEat())
            return;

        stopFallingIfNeeded();
        setAllowEat(false);
        meal = item;
        eatenItemSprite.sprite = item.icon;
        requestState(VpetState.Eat);
        animator.SetTrigger("Eat");
        if (AudioManager.Instance) AudioManager.Instance.PlaySound("pickItem");
    }

    /// <summary>按实际动画进度播放咬合音效，动作结束才结算，暂停时不推进。</summary>
    /// <param name="deltaTime">当前帧经过的时间，单位为秒。</param>
    public override void OnUpdate(float deltaTime)
    {
        if (!meal || !animator) return;
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.shortNameHash == EatState)
        {
            playing = true;
            // 第一次抬手咬下在第 10 个采样间隔，前一张握持姿势停留了三拍。
            if (!bitten && state.normalizedTime * state.length >= 1.25f)
            {
                bitten = true;
                if (AudioManager.Instance) AudioManager.Instance.PlaySound("eating");
            }
        }
        else if (playing)
        {
            ItemData item = meal;
            meal = null;
            FinishMeal(item);
        }
    }

    /// <summary>死亡或胜利打断动作时取消未结算的食物，避免后续状态残留图标。</summary>
    public override void OnExit()
    {
        if (animator) animator.ResetTrigger("Eat");
        if (eatenItemSprite) eatenItemSprite.sprite = null;
        // 正常结算已经取走 meal。只有提前中断时才在这里归还进食权限。
        if (meal && health && !health.isVpetDead) setAllowEat(true);
        meal = null;
        playing = bitten = false;
    }

    /// <summary>进食状态不额外执行物理帧行为。</summary>
    public override void OnFixedUpdate()
    {
    }

    #endregion

    #region 食物效果与辅助流程

    /// <summary>在完整吃完后按配置分派恢复、睡眠、增益或随机事件。</summary>
    /// <param name="item">已吃完的道具。</param>
    private void FinishMeal(ItemData item)
    {
        var entry = FoodEffectConfig.Draw(item.foodEffects);
        if (entry != null && !health.isVpetDead)
        {
            if (entry.action == FoodAction.Sleep)
            {
                beginSleep();
                return;
            }
            ApplyFood(entry);
        }
        // 生命结算已负责切换死亡状态，进食结束不能覆盖死亡演出。
        if (!health.isVpetDead)
        {
            requestState(VpetState.Walking);
            setAllowEat(true);
        }
    }

    /// <summary>执行已选定的效果，单项与随机食物使用相同的结算路径</summary>
    /// <param name="entry">本次抽中的效果配置</param>
    private void ApplyFood(FoodEffectConfig entry)
    {
        const EffectSource source = EffectSource.Food;
        switch (entry.action)
        {
            case FoodAction.Heal:
                health.VpetRecover(entry.amount);
                break;
            case FoodAction.Damage:
                health.TakeDamage(new DamageInfo(entry.amount, DamageSourceType.FoodEvent,
                    health.transform.position, Vector2.up * 100f, ForceMode2D.Force, true));
                break;
            case FoodAction.OnePunch:
                effect.Set(VpetStat.OnePunch, source, entry.amount);
                ObjectPoolManager.GetOrCreate().Spawn(onePunchEffect, ownerTransform.position, Quaternion.identity);
                AudioManager.Instance.PlaySound("OnePunchState");
                break;
            case FoodAction.Speed:
                effect.Set(VpetStat.Speed, source, entry.amount, entry.seconds);
                ShowBuff("speedUp", speedUpParticle, ref speedParticle, entry.seconds);
                break;
            case FoodAction.Attack:
                effect.Set(VpetStat.Damage, source, entry.amount, entry.seconds);
                effect.Set(VpetStat.Cooldown, source, entry.cooldown, entry.seconds);
                effect.Set(VpetStat.Knockback, source, 0, entry.seconds);
                ShowBuff("attackUp", attackUpParticle, ref attackParticle, entry.seconds);
                break;
            case FoodAction.Teleport:
                Teleport(entry.amount);
                break;
            case FoodAction.Bomb:
                var bomb = ObjectPoolManager.GetOrCreate().Spawn(bombPrefab, ownerTransform.position, Quaternion.identity);
                bomb.GetComponent<Item_Block_bomb>().isInstanctlyExplode = true;
                break;
        }
    }

    /// <summary>更新增益提示和跟随特效，刷新同类增益时不叠加粒子</summary>
    /// <param name="key">提示文案键</param>
    /// <param name="prefab">特效预制体</param>
    /// <param name="current">该类增益的跟随对象</param>
    /// <param name="seconds">粒子保留秒数</param>
    private void ShowBuff(string key, GameObject prefab, ref GameObject current, float seconds)
    {
        ShowText(GameWords.Get(key));
        AudioManager.Instance.PlaySound("getBuff");
        var pool = ObjectPoolManager.GetOrCreate();
        if (current && current.transform.parent == ownerTransform) pool.Release(current);
        current = pool.Spawn(prefab, ownerTransform.position, Quaternion.identity, ownerTransform);
        pool.ReleaseAfter(current, seconds);
    }

    /// <summary>
    /// 在限定范围和尝试次数内寻找可用瞬移位置，并播放音效。
    /// </summary>
    /// <param name="radius">传送搜索半径，单位为世界单位</param>
    private void Teleport(float radius)
    {
        Vector2 targetPosition = Vector2.zero;
        bool foundValidPosition = false;
        for (int i = 0; i < MaxTeleportSearchAttempts; i++)
        {
            Vector2 randomDirection = UnityEngine.Random.insideUnitCircle * radius;
            targetPosition = (Vector2)ownerTransform.position + randomDirection;
            if (environmentSensor.CanTeleportTo(targetPosition))
            {
                foundValidPosition = true;
                break;
            }
        }

        if (foundValidPosition)
            rigMotion.TeleportTo(targetPosition);
        else
            rigMotion.TeleportTo(ownerTransform.position + Vector3.up * 0.5f);
        AudioManager.Instance.PlaySound("teleport");
    }

    /// <summary>在提示画布下创建浅黄色提示文本。</summary>
    /// <param name="text">要显示的提示文本。</param>
    private void ShowText(string text)
    {
        Transform parent = figureCanvas.transform;
        ObjectPoolManager pool = ObjectPoolManager.GetOrCreate();
        GameObject figureText = pool.Spawn(textPrefab, ownerTransform.position + Vector3.up, Quaternion.identity, parent);
        TextMeshProUGUI tmp = figureText.GetComponent<TextMeshProUGUI>();
        tmp.SetText(text);
        tmp.color = new Color(1f, 1f, 0.4f, 1f);
    }

    #endregion
}
