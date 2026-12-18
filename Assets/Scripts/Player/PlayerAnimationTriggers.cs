using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerAnimationTriggers : MonoBehaviour
{
    private Player player => GetComponentInParent<Player>();

    public void AnimationTrigger()
    {
        player.AnimationTrigger();
    }

    /// <summary>只结算当前仍在播放的普攻，避免冲刺取消后迟到的命中事件。</summary>
    public void AttackTrigger(PlayerAttackConfig config)
    {
        if (player.stateMachine.currentState == player.primaryAttack)
            player.attackController.Strike(config);
    }

    /// <summary>按当前普攻动画的配置施加起手位移。</summary>
    public void AttackStart(PlayerAttackConfig config)
    {
        if (player.stateMachine.currentState == player.primaryAttack)
            player.attackController.AttackStart(config);
    }

    /// <summary>落地挥剑帧结算范围伤害，退出特殊攻击后不再响应。</summary>
    public void ThunderStrike()
    {
        if (player.stateMachine.currentState == player.Thunder)
            player.attackController.ThunderStrike();
    }

    public void ThrowKuNai()
    {
        SkillManager.instance.kunai.CreateKuNai();
    }
}
