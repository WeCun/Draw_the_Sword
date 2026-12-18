using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerPrimaryAttackState : PlayerState
{
    public int comboCounter { get; private set; } = 0;
    private static readonly int[] AttackStates =
    {
        Animator.StringToHash("Base Layer.PlayerPrimaryAttack.PlayerAttack1"),
        Animator.StringToHash("Base Layer.PlayerPrimaryAttack.PlayerAttack2"),
        Animator.StringToHash("Base Layer.PlayerPrimaryAttack.PlayerAttack3")
    };
    private bool _queued;
    private float lastAttackTime;
    private float comboWindow = 1;
    
    public PlayerPrimaryAttackState(Player _player, PlayerStateMachine _stateMachine, string _animName) : base(_player, _stateMachine, _animName)
    {
    }

    public override void Enter()
    {
        base.Enter();

        if (comboCounter > 2 || Time.time - lastAttackTime > comboWindow)
            comboCounter = 0;
        
        _queued = false;
        player.anim.SetInteger("ComboCounter", comboCounter);
        player.anim.Play(AttackStates[comboCounter], 0, 0);
    }

    public override void Exit()
    {
        base.Exit();

        player.isAttacking = false;
        comboCounter++;
        lastAttackTime = Time.time;
    }

    public override void Update()
    {
        base.Update();

        player.attackController.moveTimer -= Time.deltaTime;
        if(player.attackController.moveTimer < 0)
            player.SetZeroVelocity();
        
        // 动画结束前预输入下一刀，第三刀后回到站立。
        if (Input.GetKeyDown(KeyCode.Mouse0) && comboCounter < 2) _queued = true;
        if (!animTrigger) return;
        stateMachine.ChangeState(player.idleState);
        if (_queued) stateMachine.ChangeState(player.primaryAttack);
    }
}
