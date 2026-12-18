using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>拖动物品图标，由背包统一处理落点和属性变化。</summary>
public class UI_SlotDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private Transform _parent;
    private UI_ItemSlot _slot;

    /// <summary>记录起点，让射线可以穿过被拖拽的图标。</summary>
    public void OnBeginDrag(PointerEventData eventData)
    {
        _slot = GetComponentInParent<UI_ItemSlot>();
        _parent = transform.parent;
        transform.SetParent(transform.root);
        transform.position = eventData.position;
        GetComponent<CanvasGroup>().blocksRaycasts = false;
    }

    /// <summary>移动图标到当前指针位置。</summary>
    public void OnDrag(PointerEventData eventData)
    {
        transform.position = eventData.position;
    }

    /// <summary>还原图标层级后再交换数据，未落在格子内时取消拖拽。</summary>
    public void OnEndDrag(PointerEventData eventData)
    {
        transform.SetParent(_parent);
        transform.position = _parent.position;
        GetComponent<CanvasGroup>().blocksRaycasts = true;

        GameObject hit = eventData.pointerCurrentRaycast.gameObject;
        if (hit == null) return;
        UI_ItemSlot target = hit.GetComponentInParent<UI_ItemSlot>();
        if (target != null) Inventory.instance.MoveItem(_slot, target);
    }
}
