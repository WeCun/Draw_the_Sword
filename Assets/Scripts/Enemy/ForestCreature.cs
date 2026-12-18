using System.Collections;
using UnityEngine;

/// <summary>林地伏击怪。蜜蜂俯冲后飞回巢位，蜗牛缩壳蓄力后沿地面滑行。</summary>
public class ForestCreature : Enemy
{
    [SerializeField] private bool flying;
    private enum Phase { Watching, Preparing, Striking, Returning }
    private Phase _phase;
    private Vector2 _home;
    private Vector2 _target;
    private float _timer;
    private bool _struck;
    private const int ShellArmor = 450;

    private Vector2 AggroRange => flying ? new Vector2(9, 6) : new Vector2(5, 1.6f);

    protected override void OnDrawGizmos()
    {
        // 伏击怪没有地面和墙体探针，在场景中标出实际警戒区域。
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position + Vector3.up * 0.55f, AggroRange * 2);
    }

    protected override void Start()
    {
        base.Start();
        _home = rb.position;
        facingRight = false;
        facingDir = -1;
    }

    protected override void Update()
    {
        if (Time.timeScale == 0) return;
        _timer -= Time.deltaTime;
        Player player = PlayerManager.instance.player;
        Vector2 delta = (Vector2)player.transform.position + Vector2.down * 0.55f - rb.position;

        // 一次攻击只在蓄力开始时瞄准，给玩家躲开的机会。
        switch (_phase)
        {
            case Phase.Watching:
                if (_timer > 0 || Mathf.Abs(delta.x) > AggroRange.x || Mathf.Abs(delta.y) > AggroRange.y)
                    return;
                if (delta.x * facingDir < 0) Flip();
                _target = flying ? rb.position + delta : _home + Vector2.right * (facingDir * 3.5f);
                _target.y = Mathf.Max(_home.y - 4.5f, _target.y);
                _phase = Phase.Preparing;
                _timer = flying ? 0.6f : 1.2f;
                Intent = flying ? "DIVE" : "SHELL";
                anim.SetBool("Attack", true);
                fx.Warn(true);
                if (!flying) stats.armor.AddModifier(ShellArmor);
                break;

            case Phase.Preparing:
                if (_timer > 0) return;
                Intent = "STRIKE";
                _phase = Phase.Striking;
                _struck = false;
                fx.Warn(false);
                break;

            // 蜗牛冲到尽头才解除护甲，返回途中是攻击窗口。
            case Phase.Striking:
                if (!_struck && delta.sqrMagnitude < 1.35f)
                {
                    _struck = true;
                    stats.DoDamage(player.stats, 1, new Vector2(6, 3), 0.13f);
                }
                if ((rb.position - _target).sqrMagnitude > 0.01f) return;
                if (!flying) stats.armor.RemoveModifier(ShellArmor);
                Intent = "EXPOSED";
                _phase = Phase.Returning;
                anim.SetBool("Attack", false);
                break;

            case Phase.Returning:
                if ((rb.position - _home).sqrMagnitude > 0.01f) return;
                _phase = Phase.Watching;
                _timer = 1f;
                Intent = null;
                break;
        }
    }

    private void FixedUpdate()
    {
        if (_phase == Phase.Striking)
            rb.MovePosition(Vector2.MoveTowards(rb.position, _target, 10 * Time.fixedDeltaTime));
        else if (_phase == Phase.Returning)
            rb.MovePosition(Vector2.MoveTowards(rb.position, _home, 3 * Time.fixedDeltaTime));
    }

    /// <summary>伏击怪沿固定路径行动，受击闪烁不改变巢位。</summary>
    public override IEnumerator HitKnockback(Vector2 power, float duration)
    {
        fx.RedColorBlink();
        yield return new WaitForSeconds(0.08f);
        fx.Warn(_phase == Phase.Preparing);
    }

    /// <summary>阵亡时立即停止路径移动并闪烁退场。</summary>
    public override void Die()
    {
        base.Die();
        enabled = false;
        fx.InvokeRepeating(nameof(EntityFX.RedColorBlink), 0, 0.06f);
        Destroy(gameObject, 0.24f);
    }
}
