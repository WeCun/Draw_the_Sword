using UnityEngine;

/// <summary>夜猎期间锁定玩家脚下的落雷位置。红色预警开始后不再追踪，允许跑出或冲刺躲开。</summary>
public class NightHunt : MonoBehaviour
{
    [SerializeField] private SpriteRenderer warning;
    private const float Interval = 4f;
    private const float Telegraph = 1.1f;
    private float _timer = Interval;
    private static readonly Vector2 CenterOffset = Vector2.up * 2.1f;

    /// <summary>只在附近有守卫时推进计时，离开战斗或清场会解除预警。</summary>
    public void Tick(Enemy nearest, Player player)
    {
        if (nearest == null || Mathf.Abs(nearest.transform.position.x - player.transform.position.x) > 12)
        {
            _timer = Interval;
            if (warning.gameObject.activeSelf) warning.gameObject.SetActive(false);
            return;
        }

        _timer -= Time.deltaTime;
        if (_timer > Telegraph) return;
        if (!warning.gameObject.activeSelf)
        {
            warning.transform.position = player.Feet + CenterOffset;
            warning.gameObject.SetActive(true);
        }

        // 蓄力末段加深颜色，实际命中范围与标记一致。
        warning.color = new Color(1f, 0.19f, 0.28f, Mathf.Lerp(0.6f, 0.12f, _timer / Telegraph));
        if (_timer > 0) return;
        _timer = Interval;
        warning.gameObject.SetActive(false);
        Vector2 origin = (Vector2)warning.transform.position - CenterOffset;
        player.Feedback.Lightning(origin, true);
        Vector2 delta = player.Feet - origin;
        if (Mathf.Abs(delta.x) <= 1.1f && delta.y >= -0.6f && delta.y <= 4.8f)
            nearest.stats.DoDamage(player.stats, 1, new Vector2(0, 4), 0.1f);
    }
}
