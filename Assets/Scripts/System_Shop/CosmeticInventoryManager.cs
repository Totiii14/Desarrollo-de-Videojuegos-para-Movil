using System;
using System.Collections.Generic;
using UnityEngine;

public class CosmeticInventoryManager : MonoBehaviour
{
    public static CosmeticInventoryManager Instance { get; private set; }

    [Header("Cosméticos disponibles en la tienda")]
    [SerializeField] private CosmeticItem[] knownCosmetics;

    readonly HashSet<CosmeticItem> ownedItems = new HashSet<CosmeticItem>();
    readonly Dictionary<CosmeticSlot, CosmeticItem> equippedItems = new Dictionary<CosmeticSlot, CosmeticItem>();

    public event Action OnInventoryChanged;
    public event Action OnEquipmentChanged;

    public IReadOnlyList<CosmeticItem> KnownCosmetics => knownCosmetics;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public bool IsOwned(CosmeticItem item)
    {
        if (item == null) return false;
        return ownedItems.Contains(item);
    }

    public void GrantOwnership(CosmeticItem item)
    {
        if (item == null || ownedItems.Contains(item)) return;
        ownedItems.Add(item);
        OnInventoryChanged?.Invoke();
    }

    public CosmeticItem GetEquipped(CosmeticSlot slot)
    {
        return equippedItems.TryGetValue(slot, out CosmeticItem item) ? item : null;
    }

    public void Equip(CosmeticItem item)
    {
        if (item == null || !IsOwned(item)) return;
        equippedItems[item.Slot] = item;
        OnEquipmentChanged?.Invoke();
    }

    public void Unequip(CosmeticSlot slot)
    {
        if (!equippedItems.Remove(slot)) return;
        OnEquipmentChanged?.Invoke();
    }

    public CosmeticItem FindByID(string itemID)
    {
        foreach (CosmeticItem item in knownCosmetics)
        {
            if (item != null && item.ItemID == itemID)
                return item;
        }
        return null;
    }
}
