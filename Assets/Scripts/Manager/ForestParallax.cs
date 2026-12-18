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
        if (!PlayerManager.instance.chapter.Night) return;
        foreach (var layer in GetComponentsInChildren<SpriteRenderer>())
            layer.color = new Color(0.49f, 0.48f, 0.78f);
    }

    private void LateUpdate()
    {
        Vector3 cameraPosition = view.position;
        float offset = Mathf.Repeat(cameraPosition.x * speed + width * 0.5f, width) - width * 0.5f;
        transform.position = new Vector3(cameraPosition.x - offset, cameraPosition.y, 0);
    }
}
