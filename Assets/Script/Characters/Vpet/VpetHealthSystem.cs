using System;
using UnityEngine;

/// <summary>
/// 桌宠生命系统
/// - 结算生命、无敌与受击外力，向表现组件发布变化
/// </summary>
public class VpetHealthSystem : MonoBehaviour, IDamageable
{
    #region 生命和事件

    [Tooltip("死亡或胜利后停止常规行为")]
    public bool isVpetDead;
    /// <summary>难度配置给出的受击保护秒数</summary>
    private float invincibleTime;
    /// <summary>受击时接受外力的刚体</summary>
    private Rigidbody2D body;
    /// <summary>接收死亡通知的状态协调器</summary>
    private VpetAction action;
    /// <summary>跳过扣血当帧已经过的时间</summary>
    private int hurtFrame = -1;
    /// <summary>该角色在当前场景持有的全部增益</summary>
    public VpetEffect Effects { get; } = new();
    /// <summary>当前生命值</summary>
    public float CurrentHealth { get; private set; }
    /// <summary>当前难度的最大生命值</summary>
    public float MaxHealth { get; private set; }
    /// <summary>任何一种保护生效时都拒绝伤害</summary>
    public bool isVpetInvincible => Effects.Value(VpetStat.Protection, 0) > 0;
    /// <summary>初始化或生命变化时发布当前值和上限</summary>
    public event Action<float, float> OnHealthChanged;
    /// <summary>提供原有飘字金额和受伤标记，满血恢复仍播放提示</summary>
    public event Action<float, bool> OnFigure;

    #endregion

    #region 生命结算

    /// <summary>读入难度参数并向已启用的界面同步初始生命</summary>
    private void Start()
    {
        body = GetComponent<Rigidbody2D>();
        action = GetComponent<VpetAction>();
        var config = GameDifficultySystem.Instance.CurrentConfig;
        MaxHealth = CurrentHealth = config.vpetMaxHealth;
        invincibleTime = config.vpetInvincibleTime;
        Effects.Set(VpetStat.Recovery, EffectSource.Difficulty, config.vpetRecoverMultiplier);
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
    }

    /// <summary>按统一伤害信息处理死亡、外力和受击保护</summary>
    /// <param name="damage">伤害量和击退参数</param>
    public void TakeDamage(DamageInfo damage)
    {
        if (isVpetInvincible || isVpetDead) return;
        float before = CurrentHealth;
        CurrentHealth = Mathf.Max(0, CurrentHealth - damage.Amount);
        if (CurrentHealth < before && GameManager.Instance)
        {
            hurtFrame = Time.frameCount;
            GameManager.Instance.Accessories.Hurt();
        }
        if (CurrentHealth <= 0)
        {
            isVpetDead = true;
            action.VpetDead();
        }
        if (damage.ResetVelocity) body.velocity = Vector2.zero;
        body.AddForce(damage.Knockback * Effects.Value(VpetStat.Knockback), damage.ForceMode);
        Effects.Set(VpetStat.Protection, EffectSource.Hurt, seconds: invincibleTime, add: 1);
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        OnFigure?.Invoke(damage.Amount, true);
    }

    /// <summary>先应用恢复修正并向上取整，再限制到生命上限</summary>
    /// <param name="recoverHealth">修正前的恢复量</param>
    public void VpetRecover(float recoverHealth)
    {
        if (isVpetDead) return;
        float amount = Mathf.Ceil(Effects.Value(VpetStat.Recovery, recoverHealth));
        float previous = CurrentHealth;
        CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
        if (CurrentHealth != previous) OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        OnFigure?.Invoke(amount, false);
    }

    #endregion

    #region 饰品恢复

    /// <summary>战斗暂停、演出、结算和教学期间不推进正式饰品计时</summary>
    private void Update()
    {
        var game = GameManager.Instance;
        if (!game || isVpetDead || !game.isAllowPlayerControl || SceneTransit.Busy ||
            hurtFrame == Time.frameCount || !game.Accessories.IceCream) return;
        float amount = game.Accessories.Tick(Time.deltaTime, MaxHealth - CurrentHealth);
        if (amount <= 0) return;
        // 饰品每次固定回复一点，食物和难度加成只参与常规治疗。
        CurrentHealth += amount;
        OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        OnFigure?.Invoke(amount, false);
    }

    #endregion
}
