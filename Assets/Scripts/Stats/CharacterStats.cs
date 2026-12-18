using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

public enum StatType
{
    maxHealth,
    damage,
    critChance,
    cirtPower,
    armor,
    evasion,
    strength,
    agility,
    vitality
}

/// <summary>统一结算攻击、免伤、生命变化及死亡，伤害倍率以一为基准。</summary>
public class CharacterStats : MonoBehaviour
{
    [Header("Major stats")]
    public Stat strength;//增加1点伤害和暴击伤害
    public Stat agility;//增加1点暴击率和闪避率
    public Stat vitality;//增加3点最大生命值

    [Header("Offensive stats")] 
    public Stat damage;
    public Stat critChance;
    public Stat cirtPower;
    public Stat armorpenetration; // 护甲穿透
    
    [Header("Defensive stats")]
    public Stat armor;
    public Stat evasion;
    public Stat maxHealth;

    [Min(1)] public int armorConstant = 100;
    public int currentHealth;
    public bool isInvincible;

    public float invincibleDuration;
    public Action onHealthChanged;
    public bool IsDead { get; private set; }
    protected virtual bool Protected => isInvincible;

    /// <summary>根据初始属性和装备计算满血值。</summary>
    public virtual void Start()
    {
        currentHealth = GetMaxHealth();
        IsDead = false;
    }

    /// <summary>按攻击倍率和目标护甲结算，只有实际命中时才施加指定强度与时长的击退。</summary>
    public bool DoDamage(CharacterStats target, float multiplier, Vector2 knockback, float duration)
    {
        if (IsDead || target.IsDead || target.Protected || TargetIsAvoid(target))
            return false;

        float power = (strength.GetValue() + damage.GetValue()) * multiplier;
        if (IsCrit())
            power *= (strength.GetValue() + cirtPower.GetValue()) / 100f;

        // 零护甲时承受全额伤害，穿透不产生负护甲。
        int defense = Mathf.Max(0, target.armor.GetValue() - armorpenetration.GetValue());
        float reduction = target.armorConstant / (float)(target.armorConstant + defense);
        target.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(power * reduction)));
        if (!target.IsDead)
        {
            target.StartCoroutine(target.SetInvincible());
            Entity victim = target.GetComponent<Entity>();
            victim.SetKnockbackDir(transform);
            victim.StartCoroutine(victim.HitKnockback(knockback, duration));
        }
        return true;
    }

    /// <summary>扣除实际伤害，死亡只结算一次。</summary>
    public void TakeDamage(int amount)
    {
        if (IsDead) return;
        currentHealth = Mathf.Max(0, currentHealth - amount);
        if (onHealthChanged != null) onHealthChanged();
        if (currentHealth == 0) Die();
    }

    /// <summary>记录死亡，阻止死亡动画期间继续受击或攻击。</summary>
    public virtual void Die()
    {
        IsDead = true;
    }

    private bool IsCrit()
    {
        int totalCritChance = agility.GetValue() + critChance.GetValue();
        if (Random.Range(0, 100) < totalCritChance)
        {
            return true;
        }

        return false;
    }

    private bool TargetIsAvoid(CharacterStats _target)
    {
        int totalEvasion = _target.agility.GetValue() + _target.evasion.GetValue();

        if (Random.Range(0, 100) < totalEvasion)
        {
            Debug.Log("Miss!");
            _target.StartCoroutine("SetInvincible");
            return true;
        }

        return false;
    }

    public int GetStatValue(StatType statType)
    {
        if(statType == StatType.maxHealth) return maxHealth.GetValue();
        if(statType == StatType.damage) return damage.GetValue();
        if(statType == StatType.critChance) return critChance.GetValue();
        if(statType == StatType.cirtPower) return cirtPower.GetValue();
        if(statType == StatType.armor) return armor.GetValue();
        if(statType == StatType.evasion) return evasion.GetValue();
        if(statType == StatType.strength) return strength.GetValue();
        if(statType == StatType.agility) return agility.GetValue();
        if(statType == StatType.vitality) return vitality.GetValue();
        Debug.Log("123");
        return 0;
    }

    public int GetMaxHealth()
    {
        return maxHealth.GetValue() + vitality.GetValue() * 3;
    }

    public virtual IEnumerator SetInvincible()
    {
        isInvincible = true;
        yield return new WaitForSeconds(invincibleDuration);
        isInvincible = false;
    }
}
