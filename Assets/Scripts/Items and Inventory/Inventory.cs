using System;
using System.Collections;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

/// <summary>管理物品、穿戴效果和存档。物品标识通过场景引用的资源表解析。</summary>
public class Inventory : MonoBehaviour, ISaveManager
{
    public static Inventory instance;
    [SerializeField] private Transform inventorySlotParent;
    [SerializeField] private Transform stashSlotParent;
    [SerializeField] private Transform equipmentSlotParent;
    [SerializeField] private Transform statSlotParent;
    
    private UI_ItemSlot[] _inventorySlots;
    private UI_ItemSlot[] _stashSlots;
    private UI_EquipmentSlot[] _equipmentSlots;
    private UI_StatSlot[] _statSlots;

    [Header("Data base")] 
    [SerializeField] private List<ItemData> loadedItems;
    
    private void Awake()
    {
        if (instance != null)
            Destroy(gameObject);
        else
            instance = this;
        
        _inventorySlots = inventorySlotParent.GetComponentsInChildren<UI_ItemSlot>(true);
        _stashSlots = stashSlotParent.GetComponentsInChildren<UI_ItemSlot>(true);
        _equipmentSlots = equipmentSlotParent.GetComponentsInChildren<UI_EquipmentSlot>(true);
        _statSlots = statSlotParent.GetComponentsInChildren<UI_StatSlot>(true);
    }

    /// <summary>切换物品页或装备变动后同时刷新物品图标和角色面板。</summary>
    public void UpdateSlot()
    {
        foreach (var slot in _equipmentSlots) slot.UpdateSlot();
        foreach (var slot in _inventorySlots) slot.UpdateSlot();
        foreach (var slot in _stashSlots) slot.UpdateSlot();
        foreach (var slot in _statSlots) slot.UpdateStat();
    }

    /// <summary>按物品类型放入空格，首次获得的装备自动穿到空部位。背包满时保留场景物品。</summary>
    public bool TryPickUp(ItemData data)
    {
        UI_ItemSlot[] slots = data.itemType == ItemType.Equipment ? _inventorySlots : _stashSlots;
        foreach (var slot in slots)
        {
            if (slot.item.data != null) continue;
            slot.item = new InventoryItem(data);
            if (data is ItemData_Equipment gear && !HasEquipped(gear.equipmentType))
                ToggleEquipment(slot);
            else
                UpdateSlot();
            return true;
        }
        return false;
    }

    /// <summary>检查拾取物是否已经在背包、材料栏或穿戴栏，重试时不重复发奖。</summary>
    public bool Owns(ItemData data)
    {
        foreach (var slot in _inventorySlots)
            if (slot.item.data == data) return true;
        foreach (var slot in _equipmentSlots)
            if (slot.item.data == data) return true;
        foreach (var slot in _stashSlots)
            if (slot.item.data == data) return true;
        return false;
    }

    /// <summary>判定指定装备槽的被动能力是否生效。</summary>
    public bool HasEquipped(EquipmentType type)
    {
        foreach (var slot in _equipmentSlots)
            if (slot.equipmentType == type) return slot.item.data != null;
        return false;
    }

    /// <summary>露水瓶在击败敌人时回复生命，不复活已阵亡的主角。</summary>
    public void OnEnemyDefeated()
    {
        CharacterStats stats = PlayerManager.instance.player.stats;
        if (!stats.IsDead && HasEquipped(EquipmentType.Potion))
            stats.currentHealth = Mathf.Min(stats.currentHealth + 4, stats.GetMaxHealth());
    }

    /// <summary>快速穿戴或卸下，复用拖拽操作的部位校验和属性更新。</summary>
    public void ToggleEquipment(UI_ItemSlot source)
    {
        if (source is UI_EquipmentSlot)
        {
            foreach (var slot in _inventorySlots)
                if (slot.item.data == null)
                {
                    MoveItem(source, slot);
                    return;
                }
        }
        else if (source.item.data is ItemData_Equipment gear)
        {
            foreach (var slot in _equipmentSlots)
                if (slot.equipmentType == gear.equipmentType)
                {
                    MoveItem(source, slot);
                    return;
                }
        }
    }

    /// <summary>仅允许同类物品栏交换，装备变化按穿戴前后的生命上限差调整血量。</summary>
    public void MoveItem(UI_ItemSlot source, UI_ItemSlot target)
    {
        if (source == target) return;
        if (source is UI_EquipmentSlot)
            (source, target) = (target, source);

        if (target is UI_EquipmentSlot slot)
        {
            var next = source.item.data as ItemData_Equipment;
            if (source is UI_EquipmentSlot || source.transform.parent != inventorySlotParent ||
                (next != null && next.equipmentType != slot.equipmentType)) return;

            CharacterStats stats = PlayerManager.instance.player.stats;
            int before = stats.GetMaxHealth();
            if (target.item.data is ItemData_Equipment previous) previous.RemoveModifies();
            if (next != null) next.AddModifies();

            // 换装不提供无限回血，生命上限下降时只截断溢出的部分。
            if (stats.GetMaxHealth() < before)
                stats.currentHealth = Mathf.Min(stats.currentHealth, stats.GetMaxHealth());
        }
        else if (source.transform.parent != target.transform.parent) return;

        source.SwapItem(target);
        UpdateSlot();
    }

    /// <summary>根据稳定的物品标识恢复背包、材料堆叠和装备属性。</summary>
    public void LoadData(GameData data)
    {
        foreach (var pair in data.inventory)
            _inventorySlots[pair.Key].item = new InventoryItem(FindItem(pair.Value));

        foreach (var pair in data.stash)
        {
            var item = new InventoryItem(FindItem(pair.Key)) { stackSize = pair.Value };
            _stashSlots[data.stashPos[pair.Key]].item = item;
        }

        // 旧版存档没有记录穿戴栏。
        if (data.equipped == null)
            data.equipped = new SerializableDictionary<int, string>();
        foreach (var pair in data.equipped)
        {
            var gear = (ItemData_Equipment)FindItem(pair.Value);
            var slot = System.Array.Find(_equipmentSlots, candidate => (int)candidate.equipmentType == pair.Key);
            slot.item = new InventoryItem(gear);
            gear.AddModifies();
        }
        UpdateSlot();
    }

    private ItemData FindItem(string id)
    {
        foreach (var item in loadedItems)
            if (item.itemId == id) return item;
        throw new System.InvalidOperationException("存档物品未注册：" + id);
    }

    /// <summary>按格子索引保存背包和材料，穿戴栏使用装备部位作为键。</summary>
    public void SaveData(ref GameData data)
    {
        data.inventory.Clear();
        data.stash.Clear();
        data.stashPos.Clear();
        data.equipped.Clear();

        for (int i = 0; i < _inventorySlots.Length; i++)
        {
            if (_inventorySlots[i].item.data != null)
                data.inventory.Add(i, _inventorySlots[i].item.data.itemId);
        }

        for (int i = 0; i < _stashSlots.Length; i++)
        {
            var item = _stashSlots[i].item;
            if (item.data == null) continue;
            data.stash.Add(item.data.itemId, item.stackSize);
            data.stashPos.Add(item.data.itemId, i);
        }

        foreach (var slot in _equipmentSlots)
            if (slot.item.data != null) data.equipped.Add((int)slot.equipmentType, slot.item.data.itemId);
    }
}
