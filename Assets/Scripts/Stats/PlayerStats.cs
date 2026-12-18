using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>管理主角的受击保护与死亡流程。</summary>
public class PlayerStats : CharacterStats
{
    private Player player;

    // 冲刺和受击保护各自结束，不互相提前解除。
    protected override bool Protected => base.Protected || player.stateMachine.currentState == player.dashState;

    public override void Start()
    {
        base.Start();
        player = PlayerManager.instance.player;
    }

    public override void Die()
    {
        base.Die();
        StopAllCoroutines();
        player.fx.CancelColorChange();
        player.rb.simulated = false;
        player.stateMachine.ChangeState(player.dieState);
        StartCoroutine(player.DeadCanvas());
    }

    public override IEnumerator SetInvincible()
    {
        player.fx.InvokeRepeating("InvincibleBlink", 0,.1f);
        yield return base.SetInvincible();
        player.fx.CancelColorChange();
    }
}
