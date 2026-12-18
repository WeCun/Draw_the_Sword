using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>林间的唯一拾取物，已持有的物品在读档时隐藏。</summary>
public class ItemObject : MonoBehaviour
{
    [SerializeField] private ItemData itemData;
    private SpriteRenderer sr;

    private void OnValidate()
    {
        sr = GetComponent<SpriteRenderer>();
        sr.sprite = itemData.icon;
        gameObject.name = "Item Object - " + itemData.name;
    }

    private void Start()
    {
        if (Inventory.instance.Owns(itemData)) gameObject.SetActive(false);
    }

    /// <summary>主角拾取后自动穿戴空部位，已有装备由玩家自行决定是否替换。</summary>
    public void OnTriggerEnter2D(Collider2D collider)
    {
        if (collider.GetComponent<Player>() == null || !Inventory.instance.TryPickUp(itemData)) return;
        PlayerManager.instance.chapter.ShowPickup(itemData);
        Destroy(gameObject);
    }
}
