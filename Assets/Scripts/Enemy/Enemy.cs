using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>所有敌人共用的战斗状态、危险提示和阵亡处理。</summary>
public class Enemy : Entity
{
    public string Intent { get; protected set; }
    public EnemyStateMachine stateMachine { get; private set; }
    
    protected  override void Awake()
    {
        base.Awake();
        stateMachine = new EnemyStateMachine();
    }

    protected  override void Start()
    {
        base.Start();
    }

    protected  override void Update()
    {
        
        if (Time.timeScale == 0) return;
        base.Update();
        stateMachine.currentState.Update();
    }

    /// <summary>死亡时禁止继续挤压主角，停掉击退并结算装备效果。</summary>
    public virtual void Die()
    {
        StopAllCoroutines();
        rb.simulated = false;
        fx.CancelColorChange();
        Inventory.instance.OnEnemyDefeated();
    }

    public virtual void ChangeHitState(float _hitDuration)
    {
        
    }
    
    public override IEnumerator HitKnockback(Vector2 knockbackPower, float knockbackDuration)
    {
        ChangeHitState(knockbackDuration);
        return base.HitKnockback(knockbackPower, knockbackDuration);
    }
}
