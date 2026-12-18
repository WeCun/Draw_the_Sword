using UnityEngine;

/// <summary>火羽直线飞行。迎面挥剑或拔刀能将它弹回原主，命中后沿用普通攻击的剑意与伤害反馈。</summary>
public class FirePlume : MonoBehaviour
{
    [SerializeField] private TrailRenderer trail;
    private Sunwing _owner;
    private Vector2 _direction;
    private Vector2 _position;
    private bool _reflected;
    private float _remaining;

    /// <summary>复用火鸟身上的弹体，按本次锁定方向发射，清掉上一次留下的拖尾。</summary>
    public void Launch(Sunwing owner, Vector2 direction)
    {
        _owner = owner;
        _position = owner.rb.position;
        _direction = direction;
        _reflected = false;
        _remaining = 2.4f;
        transform.position = _position;
        transform.right = direction;
        gameObject.SetActive(true);
        trail.Clear();
        trail.startColor = new Color(1, 0.34f, 0.06f);
    }

    private void LateUpdate()
    {
        if (Time.timeScale == 0) return;
        _remaining -= Time.deltaTime;
        if (_owner.stats.IsDead || _remaining <= 0)
        {
            gameObject.SetActive(false);
            return;
        }

        // 火羽的世界坐标独立于正在俯冲的母体，折返途中持续追踪母体。
        Player player = PlayerManager.instance.player;
        if (_reflected)
        {
            _position = Vector2.MoveTowards(_position, _owner.rb.position, 21 * Time.deltaTime);
            Vector2 toOwner = _owner.rb.position - _position;
            if (toOwner.sqrMagnitude < 0.36f)
            {
                player.attackController.DealDamage(_owner, 2.5f, Vector2.zero, 0, true);
                gameObject.SetActive(false);
                return;
            }
            transform.right = toOwner;
        }
        else
        {
            _position += _direction * (8.5f * Time.deltaTime);
            Vector2 offset = _position - (player.rb.position + Vector2.down * 0.55f);
            bool slashing = player.isAttacking || player.swordTrail.emitting;
            // 只接住剑锋前方的火羽，背对攻击仍需闪避。
            if (slashing && !player.stats.IsDead && offset.x * player.facingDir >= -0.1f && offset.sqrMagnitude <= 5.76f)
            {
                _reflected = true;
                _remaining = 2;
                trail.startColor = Color.cyan;
                player.Feedback.Cast();
            }
            else if (Mathf.Abs(offset.x) < 0.66f && Mathf.Abs(offset.y) < 0.92f)
            {
                _owner.stats.DoDamage(player.stats, 0.75f, new Vector2(3, 2), 0.1f);
                gameObject.SetActive(false);
            }
            else if (Physics2D.OverlapPoint(_position, 1 << 6) != null)
                gameObject.SetActive(false);
        }
        transform.position = _position;
    }
}
