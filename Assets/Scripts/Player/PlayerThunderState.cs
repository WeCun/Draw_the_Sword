using UnityEngine;

/// <summary>落雷斩锁定原地出招，起手至收招受保护，命中与结束由动画事件驱动。</summary>
public class PlayerThunderState : PlayerState
{
    /// <summary>沿用主角状态机和特殊攻击动画。</summary>
    public PlayerThunderState(Player owner, PlayerStateMachine machine) : base(owner, machine, "Thunder") { }

    /// <summary>蓄满后可在地面或空中释放，停在出招位置。</summary>
    public override void Enter()
    {
        base.Enter();
        player.Arts.SpendFocus();
        player.SetZeroVelocity();
        player.anim.Play("Thunder", 0, 0);
        player.Feedback.Cast();
    }

    /// <summary>动画结束时按脚下地形恢复站立或下落。</summary>
    public override void Update()
    {
        base.Update();
        player.SetZeroVelocity();
        if (animTrigger)
            stateMachine.ChangeState(player.GroundDetected() ? (PlayerState)player.idleState : player.fallState);
    }
}
