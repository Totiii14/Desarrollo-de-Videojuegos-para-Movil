using System;
using System.Collections.Generic;
using UnityEngine;

// Inventario de cosméticos por unidades.
// - Cada compra suma una unidad de un item.
// - Cada unidad sólo puede estar equipada en una criatura a la vez.
// - El equipamiento se guarda por especie, así cada criatura tiene sus propios accesorios.
// - Las unidades libres = compradas - equipadas (en cualquier criatura).
public class CosmeticInventoryManager : MonoBehaviour
{
    static CosmeticInventoryManager instance;

    // Búsqueda perezosa: evita depender del orden de Awake entre scripts
    public static CosmeticInventoryManager Instance
    {
        get
        {
            if (instance == null) instance = FindAnyObjectByType<CosmeticInventoryManager>();
            return instance;
        }
    }

    [Header("Cosméticos disponibles en la tienda")]
    [SerializeField] private CosmeticItem[] knownCosmetics;

    [Header("Referencias")]
    [Tooltip("Se usa para limitar las unidades por item a la cantidad de especies.")]
    [SerializeField] private CreatureCollectionManager collection;

    readonly Dictionary<CosmeticItem, int> ownedCounts = new Dictionary<CosmeticItem, int>();
    readonly Dictionary<string, Dictionary<CosmeticSlot, CosmeticItem>> equippedBySpecies =
        new Dictionary<string, Dictionary<CosmeticSlot, CosmeticItem>>();

    string activeSpecies;

    public event Action OnInventoryChanged;
    public event Action OnEquipmentChanged;

    public IReadOnlyList<CosmeticItem> KnownCosmetics => knownCosmetics;
    public string ActiveSpecies => activeSpecies;
    public bool HasActiveSpecies => !string.IsNullOrEmpty(activeSpecies);

    void Awake()
    {
        if (instance == null) instance = this;
        if (collection == null) collection = FindAnyObjectByType<CreatureCollectionManager>();
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // ---------------- Criatura activa ----------------

    public void SetActiveSpecies(string speciesName)
    {
        if (activeSpecies == speciesName) return;
        activeSpecies = speciesName;
        OnEquipmentChanged?.Invoke();
    }

    // ---------------- Unidades ----------------

    // Máximo de unidades por item = cantidad de especies existentes
    public int MaxUnitsPerItem
    {
        get
        {
            if (collection == null) collection = FindAnyObjectByType<CreatureCollectionManager>();
            if (collection == null) return int.MaxValue;

            int count = 0;
            for (int i = 0; i < collection.Count; i++)
                if (collection.GetSpecies(i) != null) count++;
            return Mathf.Max(1, count);
        }
    }

    public int GetOwnedCount(CosmeticItem item)
    {
        if (item == null) return 0;
        return ownedCounts.TryGetValue(item, out int count) ? count : 0;
    }

    public bool IsOwned(CosmeticItem item) => GetOwnedCount(item) > 0;

    public int GetEquippedCount(CosmeticItem item)
    {
        if (item == null) return 0;
        int count = 0;
        foreach (var slots in equippedBySpecies.Values)
            if (slots.TryGetValue(item.Slot, out CosmeticItem equipped) && equipped == item)
                count++;
        return count;
    }

    public int GetFreeCount(CosmeticItem item) => GetOwnedCount(item) - GetEquippedCount(item);

    public bool CanBuyMore(CosmeticItem item) => item != null && GetOwnedCount(item) < MaxUnitsPerItem;

    public bool AddUnit(CosmeticItem item)
    {
        if (!CanBuyMore(item)) return false;
        ownedCounts[item] = GetOwnedCount(item) + 1;
        OnInventoryChanged?.Invoke();
        return true;
    }

    public void SetOwnedCount(CosmeticItem item, int count)
    {
        if (item == null) return;
        count = Mathf.Clamp(count, 0, MaxUnitsPerItem);
        if (count == 0) ownedCounts.Remove(item);
        else ownedCounts[item] = count;
        OnInventoryChanged?.Invoke();
    }

    // ---------------- Equipamiento ----------------

    // Equipado en la criatura activa (lo usan los puppets)
    public CosmeticItem GetEquipped(CosmeticSlot slot) => GetEquipped(activeSpecies, slot);

    public CosmeticItem GetEquipped(string speciesName, CosmeticSlot slot)
    {
        if (string.IsNullOrEmpty(speciesName)) return null;
        if (!equippedBySpecies.TryGetValue(speciesName, out var slots)) return null;
        return slots.TryGetValue(slot, out CosmeticItem item) ? item : null;
    }

    public bool IsEquippedOnActive(CosmeticItem item) => item != null && GetEquipped(item.Slot) == item;

    public bool CanEquipOnActive(CosmeticItem item) =>
        item != null && HasActiveSpecies && !IsEquippedOnActive(item) && GetFreeCount(item) > 0;

    public bool TryEquipOnActive(CosmeticItem item) => TryEquip(activeSpecies, item);

    // Si el slot estaba ocupado, el item anterior queda reemplazado y su unidad vuelve a estar libre
    public bool TryEquip(string speciesName, CosmeticItem item)
    {
        if (item == null || string.IsNullOrEmpty(speciesName)) return false;
        if (GetEquipped(speciesName, item.Slot) == item) return true;
        if (GetFreeCount(item) <= 0) return false;

        if (!equippedBySpecies.TryGetValue(speciesName, out var slots))
        {
            slots = new Dictionary<CosmeticSlot, CosmeticItem>();
            equippedBySpecies[speciesName] = slots;
        }

        slots[item.Slot] = item;
        OnEquipmentChanged?.Invoke();
        return true;
    }

    public void UnequipFromActive(CosmeticItem item)
    {
        if (!IsEquippedOnActive(item)) return;
        equippedBySpecies[activeSpecies].Remove(item.Slot);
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

    // ---------------- Guardado ----------------

    public void CaptureState(List<CosmeticStackSave> stacks, List<CosmeticEquipSave> equips)
    {
        foreach (var pair in ownedCounts)
        {
            if (pair.Key == null || pair.Value <= 0) continue;
            stacks.Add(new CosmeticStackSave { itemID = pair.Key.ItemID, count = pair.Value });
        }

        foreach (var species in equippedBySpecies)
        {
            foreach (var slot in species.Value)
            {
                if (slot.Value == null) continue;
                equips.Add(new CosmeticEquipSave { speciesName = species.Key, itemID = slot.Value.ItemID });
            }
        }
    }

    public void RestoreState(List<CosmeticStackSave> stacks, List<CosmeticEquipSave> equips)
    {
        ownedCounts.Clear();
        equippedBySpecies.Clear();

        if (stacks != null)
        {
            foreach (CosmeticStackSave stack in stacks)
            {
                CosmeticItem item = FindByID(stack.itemID);
                if (item != null && stack.count > 0)
                    ownedCounts[item] = Mathf.Min(stack.count, MaxUnitsPerItem);
            }
        }

        // TryEquip valida que haya unidades libres, así un save inconsistente no duplica items
        if (equips != null)
        {
            foreach (CosmeticEquipSave equip in equips)
                TryEquip(equip.speciesName, FindByID(equip.itemID));
        }

        OnInventoryChanged?.Invoke();
        OnEquipmentChanged?.Invoke();
    }
}

[Serializable]
public class CosmeticStackSave
{
    public string itemID;
    public int count;
}

[Serializable]
public class CosmeticEquipSave
{
    public string speciesName;
    public string itemID;
}
