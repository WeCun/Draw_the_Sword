using UnityEngine;

/// <summary>让并排铺设的森林图层随镜头循环，远景与近景保持不同滚动速度。</summary>
[DefaultExecutionOrder(1000)]
public class ForestParallax : MonoBehaviour
{
    [SerializeField] private Transform view;
    [SerializeField] private float speed;
    [SerializeField] private float width;

    private void Start()
    {
        var chapter = PlayerManager.instance.chapter;
        if (chapter.Emberfall)
        {
            gameObject.SetActive(false);
            return;
        }

        if (!chapter.Night) return;
        // 保留薄雾与树影各自的透明度，避免夜间树冠变成不透光的色块。
        foreach (var layer in GetComponentsInChildren<SpriteRenderer>())
            layer.color *= new Color(0.42f, 0.51f, 0.82f);
    }

    private void LateUpdate()
    {
        Vector3 cameraPosition = view.position;
        float offset = Mathf.Repeat(cameraPosition.x * speed + width * 0.5f, width) - width * 0.5f;
        transform.position = new Vector3(cameraPosition.x - offset, cameraPosition.y, 0);
    }
}
