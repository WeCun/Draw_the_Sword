using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class KuNai_Skill_Controller : MonoBehaviour
{
    private Rigidbody2D rb;
    private float _damageMultiplier;
    private Vector2 knockback;
    private float knockbackDuration;
    
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        StartCoroutine(DestorySelf());
    }

    public void SetKuNai(float _kunaiGrivaty, Vector2 _finnalDir, float multiplier, Vector2 _knockback, float _knockbackDuration)
    {
        rb.gravityScale = _kunaiGrivaty;      
        rb.linearVelocity = _finnalDir;
        _damageMultiplier = multiplier;
        knockback = _knockback;
        knockbackDuration = _knockbackDuration;
    }

    private void Update()
    {
        transform.right = rb.linearVelocity;
    }

    public void OnTriggerEnter2D(Collider2D collider)
    {
        // 飞刀可穿过拾取物和施放者，仅在地形或敌人处消失。
        if (collider.isTrigger || collider.GetComponent<Player>() != null) return;
        if (collider.TryGetComponent(out Enemy enemy))
            PlayerManager.instance.player.attackController.DealDamage(enemy, _damageMultiplier, knockback, knockbackDuration, true);
        Destroy(gameObject);
    }

    IEnumerator DestorySelf()
    {
        yield return new WaitForSeconds(20.0f);
        Destroy(gameObject);
    }
}
