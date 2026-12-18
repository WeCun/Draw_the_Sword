using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>冲锋前锁定方向，撞墙或到达悬崖时露出破绽。</summary>
public class PigKingRunState : EnemyState
{
    private readonly PigKing _enemy;
    private bool _recovering;
    private bool _struck;
    private bool _returnCharge;
    public bool WindingUp { get; private set; }

    /// <summary>沿用野猪状态机和奔跑动画。</summary>
    public PigKingRunState(Enemy owner, EnemyStateMachine machine, string animation, PigKing enemy)
        : base(owner, machine, animation)
    {
        _enemy = enemy;
    }

    /// <summary>一次冲锋最多折返一次。</summary>
    public override void Start()
    {
        base.Start();
        _returnCharge = _enemy.Enraged;
        Prepare();
    }

    private void Prepare()
    {
        _enemy.LockDirection();
        _enemy.SetZeroVelocity();
        WindingUp = true;
        _recovering = false;
        _struck = false;
        stateTimer = _enemy.Enraged ? 0.42f : _enemy.windup;
        _enemy.SetIntent(_enemy.Enraged ? "DOUBLE CHARGE" : "WINDUP", true);
    }

    /// <summary>预警、冲锋和喘息期间均允许被玩家攻击。</summary>
    public override void Update()
    {
        base.Update();
        if (_recovering)
        {
            if (stateTimer <= 0) stateMachine.ChangeState(_enemy.idleState);
            return;
        }

        // 预警结束后只沿锁定的方向冲刺。
        if (WindingUp)
        {
            if (stateTimer > 0) return;
            WindingUp = false;
            _enemy.SetIntent("CHARGE", false);
            stateTimer = _enemy.chargeDuration;
        }

        // 及时停在平台边缘，玩家可以诱导野猪撞墙。
        if (stateTimer <= 0 || _enemy.WallDetected() || !_enemy.GroundDetected())
        {
            if (_returnCharge)
            {
                _returnCharge = false;
                Prepare();
                return;
            }
            _recovering = true;
            _enemy.SetZeroVelocity();
            _enemy.SetIntent("EXPOSED", false);
            stateTimer = _enemy.isBoss ? 1.65f : 1.1f;
            return;
        }

        // 同一次冲锋穿过主角时只结算一次，闪避成功也消耗这次攻击。
        _enemy.SetVelocity(_enemy.facingDir * _enemy.runSpeed, rb.linearVelocity.y);
        if (!_struck && _enemy.DetectPlayer())
        {
            _struck = true;
            _enemy.stats.DoDamage(PlayerManager.instance.player.stats, 1, _enemy.knockBackForce, _enemy.knockBackDuration);
        }
    }

    /// <summary>受击、死亡和正常结束都要清理预警。</summary>
    public override void Exit()
    {
        base.Exit();
        WindingUp = false;
        _enemy.SetIntent(null, false);
    }
}
