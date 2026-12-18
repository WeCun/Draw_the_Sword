using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>冲刺期间按下攻击键触发拔刀斩。</summary>
public class PlayerDashState : PlayerState
{
    public PlayerDashState(Player _player, PlayerStateMachine _stateMachine, string _animName) : base(_player, _stateMachine, _animName)
    {
    }

    public override void Enter()
    {
        base.Enter();
        player.anim.Play("playerDash", 0, 0);
        
        stateTimer = player.dashTime;
    }

    public override void Exit()
    {
        base.Exit();
        player.swordTrail.emitting = false;
    }

    public override void Update()
    {
        base.Update();
        
        if (Input.GetKeyDown(KeyCode.Mouse0) && !player.swordTrail.emitting)
            player.attackController.BeginDraw();
        if (player.swordTrail.emitting)
            player.attackController.DrawSlash();

        player.SetVelocity(player.dashSpeed * player.dashDir, 0);
        
        if(stateTimer < 0)
            stateMachine.ChangeState(player.GroundDetected() ? (PlayerState)player.idleState : player.fallState);
    }
}
