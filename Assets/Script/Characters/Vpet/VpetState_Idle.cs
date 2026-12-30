using UnityEngine;

/// <summary>
/// 桌宠待机状态
/// - 回到站立姿态，保留物理速度与外部流程决定的出发时机
/// </summary>
public sealed class VpetState_Idle : VpetStateBase
{
    #region 待机表现

    /// <summary>控制桌宠站立与行走混合的动画器</summary>
    private readonly Animator animator;

    /// <summary>关联桌宠动画器，允许独立构建空状态机</summary>
    /// <param name="animator">桌宠主体动画器</param>
    public VpetState_Idle(Animator animator = null) : base(VpetState.Idle)
    {
        this.animator = animator;
    }

    /// <summary>结束移动表现，让动画器按已有过渡回到待机</summary>
    public override void OnEnter()
    {
        if (animator) animator.SetBool("isWalk", false);
    }

    #endregion
}
