using UnityEngine;

/// <summary>空中下斩命中后弹起，未命中则落地收招。</summary>
public class PlayerAirAttackState : PlayerState
{
    /// <summary>使用主角的空中攻击动画和原有移动状态机。</summary>
    public PlayerAirAttackState(Player owner, PlayerStateMachine machine) : base(owner, machine, "AirAttack") { }

    /// <summary>下斩起手阶段稍微保留横向惯性。</summary>
    public override void Enter()
    {
        base.Enter();
        stateTimer = 0.1f;
        player.anim.Play("AirAttack", 0, 0);
        player.SetVelocity(rb.linearVelocity.x * 0.6f, 0);
    }

    /// <summary>下落期间持续判定，命中首个目标后结束下斩。</summary>
    public override void Update()
    {
        base.Update();
        if (stateTimer > 0) return;

        if (player.attackController.Plunge())
        {
            player.SetVelocity(xInput * player.moveSpeed, player.doubleJumpForce * 0.8f);
            stateMachine.ChangeState(player.fallState);
        }
        else if (player.GroundDetected())
            stateMachine.ChangeState(player.idleState);
        else
            player.SetVelocity(xInput * player.moveSpeed * 0.5f, -18);
    }
}
