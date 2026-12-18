using UnityEngine;

/// <summary>让云海画面铺满正交镜头，行走时缓慢掠过远山，夜猎时压低天光。</summary>
[DefaultExecutionOrder(1000)]
public class EmberSky : MonoBehaviour
{
    [SerializeField] private Camera view;
    [SerializeField] private SpriteRenderer sky;
    [SerializeField] private AudioSource music;
    [SerializeField] private AudioClip theme;

    private void Start()
    {
        music.clip = theme;
        music.loop = true;
        music.Play();
        if (PlayerManager.instance.chapter.Night)
            sky.color = new Color(0.48f, 0.46f, 0.78f);
    }

    private void LateUpdate()
    {
        Vector3 cameraPosition = view.transform.position;
        Vector2 size = sky.sprite.bounds.size;
        float height = view.orthographicSize * 2;
        float width = height * Mathf.Max(view.aspect, 16f / 9f);
        float scale = Mathf.Max(height / size.y, width / size.x) * 1.105f;
        sky.transform.localScale = Vector3.one * scale;

        // 两端均限制在背景留白内，宽屏和窗口缩放时不会露出森林图层。
        float margin = (size.x * scale - width) * 0.44f;
        float progress = Mathf.InverseLerp(transform.parent.position.x, transform.parent.position.x + 105, cameraPosition.x);
        transform.position = new Vector3(cameraPosition.x + Mathf.Lerp(margin, -margin, progress), cameraPosition.y - 0.72f, 0);
    }
}
