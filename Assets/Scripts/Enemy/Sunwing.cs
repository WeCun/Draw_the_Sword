using System.Collections;
using UnityEngine;

/// <summary>云桥火鸟先向玩家投出火羽，再沿预警线俯冲。凤凰半血后扩大齐射并追加一次俯冲。</summary>
public class Sunwing : Enemy
{
    [SerializeField] private bool boss;
    [SerializeField] private SpriteRenderer bird;
    [SerializeField] private Sprite[] wings;
    [SerializeField] private FirePlume plume;
    [SerializeField] private LineRenderer warning;
    [SerializeField] private AudioSource calls;
    [SerializeField] private AudioClip volley;
    [SerializeField] private AudioClip cry;
    private enum Phase { Watching, Volley, Circling, Aiming, Diving, Resting, Returning }
    private Phase _phase;
    private FirePlume[] _plumes;
    private Vector2 _home;
    private Vector2 _destination;
    private float _timer;
    private bool _secondDive;
    private bool _struck;
    private bool Enraged => boss && stats.currentHealth * 2 <= stats.GetMaxHealth();

    protected override void OnDrawGizmos()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, 12);
    }

    protected override void Start()
    {
        base.Start();
        _home = rb.position;
        _plumes = new FirePlume[boss ? 5 : 1];
        _plumes[0] = plume;
        for (int i = 1; i < _plumes.Length; i++)
            _plumes[i] = Instantiate(plume, transform);
    }

    protected override void Update()
    {
        if (Time.timeScale == 0) return;
        Player player = PlayerManager.instance.player;
        Vector2 target = player.rb.position + Vector2.down * 0.55f;
        Vector2 delta = target - rb.position;
        _timer -= Time.deltaTime;

        // 翅膀往返拍动，俯冲时收翅，蓄力后固定朝向方便判断。
        int frame = (int)(Time.time * (Enraged ? 14 : 10)) % 6;
        bird.sprite = wings[_phase == Phase.Diving ? 2 : frame > 3 ? 6 - frame : frame];
        if (_phase == Phase.Watching || _phase == Phase.Circling || _phase == Phase.Volley)
            bird.flipX = delta.x > 0;

        switch (_phase)
        {
            case Phase.Watching:
                // 从低桥攀升时，先让玩家接近本层桥面再进入交战。
                if (_timer > 0 || delta.y < -5.5f || delta.sqrMagnitude > 144 || player.stats.IsDead) return;
                _phase = Phase.Volley;
                _timer = 0.8f;
                Intent = Enraged ? "FLARE" : "VOLLEY";
                fx.Warn(true);
                break;
            case Phase.Volley:
                if (_timer > 0) return;
                fx.Warn(false);
                Fire(delta.normalized);
                _phase = Phase.Circling;
                _timer = 1.65f;
                Intent = "PARRY";
                break;
            case Phase.Circling:
                if (_timer > 0) return;
                _secondDive = Enraged;
                Aim(target);
                break;
            case Phase.Aiming:
                if (_timer > 0) return;
                _phase = Phase.Diving;
                _struck = false;
                warning.enabled = false;
                fx.Warn(false);
                Intent = "DIVE";
                break;
            case Phase.Diving:
                if (!_struck && delta.sqrMagnitude < (boss ? 2.4f : 1.25f))
                {
                    _struck = true;
                    stats.DoDamage(player.stats, 1, new Vector2(5, 3), 0.12f);
                }
                if ((rb.position - _destination).sqrMagnitude > 0.01f) return;
                _phase = Phase.Resting;
                _timer = _secondDive ? 0.24f : 1.35f;
                Intent = _secondDive ? "AGAIN" : "EXPOSED";
                break;
            case Phase.Resting:
                if (_timer > 0) return;
                if (_secondDive)
                {
                    _secondDive = false;
                    Aim(target);
                    return;
                }
                _phase = Phase.Returning;
                bird.flipX = _home.x > rb.position.x;
                Intent = null;
                break;
            case Phase.Returning:
                if ((rb.position - _home).sqrMagnitude > 0.01f) return;
                _phase = Phase.Watching;
                _timer = 0.5f;
                break;
        }
    }

    private void Fire(Vector2 direction)
    {
        calls.PlayOneShot(volley);
        int side = boss ? (Enraged ? 2 : 1) : 0;
        for (int i = -side; i <= side; i++)
            _plumes[i + side].Launch(this, Quaternion.Euler(0, 0, i * 16) * direction);
    }

    private void Aim(Vector2 target)
    {
        // 锁定后不追踪玩家。落点限制在巢位附近，避免把火鸟引进上一段或桥下。
        _destination.x = Mathf.Clamp(target.x, _home.x - 11, _home.x + 11);
        // 每座桥的巢位都在桥面上方四格，按本段高度限制俯冲，允许攻击高枝上的玩家。
        _destination.y = Mathf.Clamp(target.y, _home.y - 3f, _home.y + 1f);
        bird.flipX = _destination.x > rb.position.x;
        warning.SetPosition(0, rb.position);
        warning.SetPosition(1, _destination);
        warning.enabled = true;
        calls.PlayOneShot(cry);
        _phase = Phase.Aiming;
        _timer = Enraged ? 0.63f : 0.9f;
        Intent = "LOCKED";
        fx.Warn(true);
    }

    private void FixedUpdate()
    {
        if (_phase == Phase.Diving)
            rb.MovePosition(Vector2.MoveTowards(rb.position, _destination, 17 * Time.fixedDeltaTime));
        else if (_phase == Phase.Returning)
            rb.MovePosition(Vector2.MoveTowards(rb.position, _home, 7 * Time.fixedDeltaTime));
    }

    /// <summary>受击时保留锁定的轨迹，闪烁结束后按当前招式还原预警色。</summary>
    public override IEnumerator HitKnockback(Vector2 power, float duration)
    {
        fx.RedColorBlink();
        yield return new WaitForSeconds(0.08f);
        fx.Warn(_phase == Phase.Volley || _phase == Phase.Aiming);
    }

    /// <summary>收回预警与场上火羽，按常规击杀发放药瓶治疗。</summary>
    public override void Die()
    {
        base.Die();
        enabled = false;
        warning.enabled = false;
        foreach (var shot in _plumes) shot.gameObject.SetActive(false);
        fx.InvokeRepeating(nameof(EntityFX.RedColorBlink), 0, 0.06f);
        Destroy(gameObject, 0.24f);
    }
}
