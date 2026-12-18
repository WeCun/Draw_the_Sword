using System;
using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>野猪巡逻与冲锋，猪王在半血后追加折返冲锋。</summary>
public class PigKing : Enemy
{
    public float idleTime;
    
    public bool isBoss;
    public float chargeDuration;
    public float runSpeed;
    public float windup;
    public float hitDuration;

    [Header("Walk")]
    public float walkTime;
    public float walkSpeed;
    
    public bool Enraged => isBoss && stats.currentHealth * 2 <= stats.GetMaxHealth();
    [Header("Attack")]
    public Vector2 knockBackForce;
    public float knockBackDuration;
    
    
    public PigKingIdleState idleState { get; private set; }
    public PigKingWalkState walkState { get; private set; }
    public PigKingRunState runState { get; private set; }
    public PigKingHitState hitState { get; private set; }
    public PigKingDieState dieState { get; private set; }
    public LayerMask whatIsPlayer;
    public float playerCheckDis;
    
    public Transform attackPoint;
    public float attackRadius;
    
    protected override void Awake()
    {
        base.Awake();
        idleState = new PigKingIdleState(this, stateMachine, "Idle", this);
        walkState = new PigKingWalkState(this, stateMachine, "Walk", this); 
        runState = new PigKingRunState(this, stateMachine, "Run", this);
        hitState = new PigKingHitState(this, stateMachine, "Hit", this);
        dieState = new PigKingDieState(this, stateMachine, "Die", this);
        
        facingRight = false;
        facingDir = -1;
    }

    protected override void Start()
    {
        base.Start();
        stateMachine.Initialize(idleState);
    }
    
    /// <summary>根据玩家所在方向锁定冲锋朝向，蓄力后不再追踪。</summary>
    public void LockDirection()
    {
        if ((PlayerManager.instance.player.transform.position.x - transform.position.x) * facingDir < 0)
            Flip();
    }

    /// <summary>显示本次攻击的预警或可反击的破绽。</summary>
    public void SetIntent(string intent, bool warning)
    {
        Intent = intent;
        fx.Warn(warning);
    }

    /// <summary>首领不被普通攻击打断冲锋。</summary>
    public override IEnumerator HitKnockback(Vector2 power, float duration)
    {
        if (!isBoss)
            return base.HitKnockback(power, duration);
        return FlashBoss();
    }

    private IEnumerator FlashBoss()
    {
        fx.RedColorBlink();
        yield return new WaitForSeconds(0.08f);
        fx.CancelColorChange();
        fx.Warn(stateMachine.currentState == runState && runState.WindingUp);
    }

    /// <summary>普通野猪受击后进入对应时长的硬直。</summary>
    public override void ChangeHitState(float duration)
    {
        hitDuration = duration;
        stateMachine.ChangeState(hitState);
    }

    /// <summary>停止移动并交给原有死亡动画事件销毁。</summary>
    public override void Die()
    {
        base.Die();
        stateMachine.ChangeState(dieState);
        anim.Play("pigkingDie", 0, 0);
    }

    /// <summary>只在同一高度附近发现玩家，避免对高台持续空冲。</summary>
    public bool PlayerDetected()
    {
        Vector2 delta = PlayerManager.instance.player.transform.position - transform.position;
        return Mathf.Abs(delta.x) <= playerCheckDis && Mathf.Abs(delta.y) < 2.3f;
    }

    protected override void OnDrawGizmos()
    {
        base.OnDrawGizmos();
        Gizmos.color = Color.red;
        //检测任务的线
        Gizmos.DrawLine(wallCheck.position+ new Vector3(0, .15f), new Vector3(wallCheck.position.x + playerCheckDis * facingDir, wallCheck.position.y + 0.15f));
        //角色受到伤害的范围
        Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
    }

    //检测角色是否进入攻击范围
    public bool DetectPlayer()
    {
        Collider2D collider = Physics2D.OverlapCircle(attackPoint.position, attackRadius, whatIsPlayer);
        if (collider != null)
        {
            return true;
        }

        return false;
    }
}
