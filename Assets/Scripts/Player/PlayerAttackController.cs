using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

/// <summary>在角色跟随的攻击范围内结算挥剑、拔刀和空中下斩。</summary>
public class PlayerAttackController
{
    private enum StrikeType { Normal, Draw, Thunder }

    private Transform attackCheck;
    private Player player;
    public PlayerAttackConfig attackConfig;
    public float moveTimer;
    
    private readonly Collider2D[] _targets = new Collider2D[16];
    private readonly HashSet<Enemy> _dashHits = new HashSet<Enemy>();
    private readonly ContactFilter2D _filter = new ContactFilter2D { useLayerMask = true, layerMask = 1 << 8 };

    /// <summary>绑定当前场景的主角攻击点。</summary>
    public PlayerAttackController()
    {
        player = PlayerManager.instance.player;
        attackCheck = player.attackCheck;
    }

    /// <summary>以当前朝向和动画配置施加短距离的攻击位移。</summary>
    public void AttackStart(PlayerAttackConfig _attackConfig)
    {
        attackConfig = _attackConfig;
        player.isAttacking = true;
        float attackDir = player.facingDir;
        float xInput = Input.GetAxisRaw("Horizontal");
        if (xInput != 0) attackDir = xInput;
        player.SetVelocity(_attackConfig.movement.x * attackDir, _attackConfig.movement.y);
        moveTimer = _attackConfig.movementTime;
    }
    
    /// <summary>按动画事件传入的攻击配置完成本段普攻。</summary>
    public void Strike(PlayerAttackConfig config)
    {
        Vector2 origin = (Vector2)attackCheck.position + new Vector2(config.offsetX * player.facingDir, config.offsetY);
        int count = config.shape == AttackShape.Circle
            ? Physics2D.OverlapCircle(origin, config.range, _filter, _targets)
            : Physics2D.OverlapBox(origin, config.size, 0, _filter, _targets);
        Hit(count, config.damageMultiplier * player.Arts.ComboPower, config.knockbackPower, config.knockbackTime, StrikeType.Normal);
    }

    /// <summary>开启一次新拔刀，整段冲刺内同一敌人只结算一次。</summary>
    public void BeginDraw()
    {
        _dashHits.Clear();
        player.swordTrail.emitting = true;
    }

    /// <summary>沿冲刺方向持续扫过身前范围。</summary>
    public void DrawSlash()
    {
        int count = Physics2D.OverlapBox(attackCheck.position, new Vector2(3.4f, 2.3f), 0, _filter, _targets);
        float power = Inventory.instance.HasEquipped(EquipmentType.Amulet) ? 2.8f : 1.9f;
        Hit(count, power + player.Arts.DrawBonus, new Vector2(6, 3), 0.18f, StrikeType.Draw);
    }

    /// <summary>脚下有可受击敌人时返回命中结果，用于触发反弹。</summary>
    public bool Plunge()
    {
        Vector2 center = (Vector2)player.transform.position + Vector2.down * 1.3f;
        int count = Physics2D.OverlapBox(center, new Vector2(2.6f, 1.9f), 0, _filter, _targets);
        return Hit(count, 1.5f, new Vector2(3, 1), 0.12f, StrikeType.Normal);
    }

    /// <summary>在三道雷柱的覆盖范围内一次结算所有目标，潮汐回血每次施放只触发一次。</summary>
    public void ThunderStrike()
    {
        Vector2 ground = player.ThunderOrigin();
        player.Feedback.Lightning(ground, false);
        int count = Physics2D.OverlapBox(ground + Vector2.up * 2.35f, new Vector2(10, 5.5f), 0, _filter, _targets);
        if (Hit(count, 3.8f, new Vector2(6, 2), 0.16f, StrikeType.Thunder))
        {
            CharacterStats stats = player.stats;
            stats.currentHealth = Mathf.Min(stats.GetMaxHealth(), stats.currentHealth + player.Arts.ThunderHealing);
        }
    }

    private bool Hit(int count, float power, Vector2 force, float duration, StrikeType type)
    {
        bool landed = false;
        for (int i = 0; i < count; i++)
        {
            Enemy enemy = _targets[i].GetComponent<Enemy>();
            if (type == StrikeType.Draw && !_dashHits.Add(enemy)) continue;
            landed |= DealDamage(enemy, power, force, duration, type != StrikeType.Thunder);
        }
        return landed;
    }

    /// <summary>近战和飞刀按实际掉血显示数字，落雷产生的命中不返还剑意。</summary>
    public bool DealDamage(Enemy enemy, float power, Vector2 force, float duration, bool gainFocus)
    {
        int before = enemy.stats.currentHealth;
        if (!player.stats.DoDamage(enemy.stats, power, force, duration)) return false;
        bool ready = gainFocus && player.Arts.GainFocus();
        player.Feedback.Hit(enemy.transform.position, before - enemy.stats.currentHealth, ready);
        return true;
    }
}
