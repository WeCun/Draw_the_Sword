using TMPro;
using UnityEngine;

/// <summary>复用少量世界空间特效，按真实掉血量显示数字，声音走项目已有混音器。</summary>
public class CombatFeedback : MonoBehaviour
{
    [SerializeField] private AudioSource source;
    [SerializeField] private AudioClip hit;
    [SerializeField] private AudioClip charged;
    [SerializeField] private AudioClip cast;
    [SerializeField] private AudioClip thunder;
    [SerializeField] private AudioClip lantern;
    [SerializeField] private Sprite[] sparks;
    [SerializeField] private Sprite[] bolts;
    [SerializeField] private SpriteRenderer effect;

    private struct Burst
    {
        public SpriteRenderer sprite;
        public TextMeshPro label;
        public Sprite[] frames;
        public float elapsed;
    }

    private readonly Burst[] _bursts = new Burst[10];
    private int _next;

    private void Awake()
    {
        for (int i = 0; i < _bursts.Length; i++)
        {
            var sprite = i == 0 ? effect : Instantiate(effect, effect.transform.parent);
            _bursts[i].sprite = sprite;
            _bursts[i].label = sprite.GetComponentInChildren<TextMeshPro>(true);
        }
    }

    /// <summary>仅在命中时显示实际扣血，蓄满的最后一击附带提示音。</summary>
    public void Hit(Vector3 position, int amount, bool ready)
    {
        source.PlayOneShot(ready ? charged : hit);
        Play(position, sparks, 1.18f, Color.white, amount);
    }

    /// <summary>播放落雷起手的蓄能声。</summary>
    public void Cast() => source.PlayOneShot(cast);

    /// <summary>营灯修习完成时给予提示。</summary>
    public void LightLantern() => source.PlayOneShot(lantern);

    /// <summary>玩家技能覆盖左右和中心，夜猎的红雷只覆盖预告列。</summary>
    public void Lightning(Vector3 ground, bool hostile)
    {
        source.PlayOneShot(thunder);
        int side = hostile ? 0 : 1;
        for (int i = -side; i <= side; i++)
        {
            Vector3 center = ground + new Vector3(i * 3.25f, 2.4f, 0);
            Play(center, bolts, 5.6f, hostile ? new Color(1, 0.24f, 0.33f) : new Color(1, 1, 1, 0.83f), 0);
        }
    }

    private void Play(Vector3 position, Sprite[] frames, float width, Color tint, int damage)
    {
        ref Burst burst = ref _bursts[_next];
        _next = (_next + 1) % _bursts.Length;
        burst.frames = frames;
        burst.elapsed = 0;
        burst.sprite.transform.position = position;
        burst.sprite.transform.localScale = Vector3.one * (width / frames[0].bounds.size.x);
        burst.sprite.sprite = frames[0];
        // 雷光衬在敌我角色身后，伤害数字和命中火花留在前景。
        burst.sprite.sortingOrder = damage > 0 ? 12 : 1;
        burst.sprite.color = tint;
        burst.label.gameObject.SetActive(damage > 0);
        if (damage > 0)
        {
            burst.label.SetText("{0}", damage);
            burst.label.transform.localScale = Vector3.one * (0.1f / burst.sprite.transform.localScale.x);
            burst.label.color = Color.white;
            burst.label.transform.position = position + Vector3.up;
        }
        burst.sprite.gameObject.SetActive(true);
    }

    private void Update()
    {
        for (int i = 0; i < _bursts.Length; i++)
        {
            ref Burst burst = ref _bursts[i];
            if (!burst.sprite.gameObject.activeSelf) continue;
            burst.elapsed += Time.deltaTime;
            int frame = (int)(burst.elapsed * 26);
            if (burst.elapsed >= 0.52f)
            {
                burst.sprite.gameObject.SetActive(false);
                continue;
            }

            burst.sprite.sprite = frame < burst.frames.Length ? burst.frames[frame] : null;
            if (!burst.label.gameObject.activeSelf) continue;
            burst.label.transform.position += Vector3.up * (Time.deltaTime * 1.8f);
            burst.label.alpha = Mathf.Clamp01((0.52f - burst.elapsed) * 4);
        }
    }
}
