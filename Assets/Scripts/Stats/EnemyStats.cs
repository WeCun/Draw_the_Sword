using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>将敌人的死亡交给自身行为处理，普通怪和首领共用血量初始化。</summary>
public class EnemyStats : CharacterStats
{
    /// <summary>死亡后立即停止碰撞，再播放退场表现。</summary>
    public override void Die()
    {
        base.Die();
        GetComponent<Enemy>().Die();
    }
}
