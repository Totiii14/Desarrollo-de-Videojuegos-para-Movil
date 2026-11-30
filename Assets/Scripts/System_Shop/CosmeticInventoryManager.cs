using System;
using System.Collections.Generic;
using UnityEngine;

// Cosméticos comprados (por unidades) y qué tiene equipado cada especie.
// Cada unidad se puede usar en una sola mascota a la vez: libres = compradas - equipadas.
public class CosmeticInventoryManager : MonoBehaviour
{
    static CosmeticInventoryManager instance;

    // Si alguien lo pide antes de su Awake, lo busca en la escena
    public static CosmeticInventoryManager Instance
    {
        get
        {
            if (instance == null) instance = FindAnyObjectByType<CosmeticInventoryManager>();
            return instance;
        }
    }

    [Header("Cosméticos de la tienda")]
    [SerializeField] private CosmeticItem[] knownCosmetics;

    [Header("Referencias")]
    [Tooltip("Limita las unidades por ítem a la cantidad de especies. Si está vacío lo busca en la escena")]
    [SerializeField] private CreatureCollectionManager collection;

    readonly Dictionary<CosmeticItem, int> ownedCounts = new Dictionary<CosmeticItem, int>();
    readonly Dictionary<string, Dictionary<CosmeticSlot, CosmeticItem>> equippedBySpecies =
        new Dictionary<string, Dictionary<CosmeticSlot, CosmeticItem>>();

    string activeSpecies;

    public event Action OnInventoryChanged;
    public event Action OnEquipmentChanged;

    public IReadOnlyList<CosmeticItem> KnownCosmetics => knownCosmetics;
    public bool HasActiveSpecies => !string.IsNullOrEmpty(activeSpecies);

    void Awake()
    {
        if (instance == null) instance = this;
    }

    // El guardado puede usarla antes del Awake, por eso se busca a demanda
    CreatureCollectionManager Collection =>
        collection != null ? collection : collection = FindAnyObjectByType<CreatureCollectionManager>();

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // La mascota activa cambió: los títeres redibujan sus cosméticos
    public void SetActiveSpecies(string speciesName)
    {
        if (activeSpecies == speciesName) return;
        activeSpecies = speciesName;
        OnEquipmentChanged?.Invoke();
    }

    // ---------- Unidades ----------

    // Como mucho una unidad por especie
    public int MaxUnitsPerItem
    {
        get
        {
            int count = 0;
            for (int i = 0; i < Collection.Count; i++)
                if (Collection.GetSpecies(i) != null) count++;
            return Mathf.Max(1, count);
        }
    }

    public int GetOwnedCount(CosmeticItem item)
    {
        if (item == null) return 0;
        return ownedCounts.TryGetValue(item, out int count) ? count : 0;
    }

    // En cuántas especies está puesto
    public int GetEquippedCount(CosmeticItem item)
    {
        if (item == null) return 0;
        int count = 0;
        foreach (Dictionary<CosmeticSlot, CosmeticItem> slots in equippedBySpecies.Values)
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

    // ---------- Equipamiento ----------

    // Lo equipado en la mascota activa (lo usan los títeres)
    public CosmeticItem GetEquipped(CosmeticSlot slot) => GetEquipped(activeSpecies, slot);

    public CosmeticItem GetEquipped(string speciesName, CosmeticSlot slot)
    {
        if (string.IsNullOrEmpty(speciesName)) return null;
        if (!equippedBySpecies.TryGetValue(speciesName, out Dictionary<CosmeticSlot, CosmeticItem> slots)) return null;
        return slots.TryGetValue(slot, out CosmeticItem item) ? item : null;
    }

    public bool IsEquippedOnActive(CosmeticItem item) => item != null && GetEquipped(item.Slot) == item;

    public bool TryEquipOnActive(CosmeticItem item) => TryEquip(activeSpecies, item);

    public void UnequipFromActive(CosmeticItem item)
    {
        if (!IsEquippedOnActive(item)) return;
        equippedBySpecies[activeSpecies].Remove(item.Slot);
        OnEquipmentChanged?.Invoke();
    }

    // Si el slot estaba ocupado, reemplaza lo anterior (esa unidad queda libre)
    bool TryEquip(string speciesName, CosmeticItem item)
    {
        if (item == null || string.IsNullOrEmpty(speciesName)) return false;
        if (GetEquipped(speciesName, item.Slot) == item) return true;
        if (GetFreeCount(item) <= 0) return false;

        if (!equippedBySpecies.TryGetValue(speciesName, out Dictionary<CosmeticSlot, CosmeticItem> slots))
        {
            slots = new Dictionary<CosmeticSlot, CosmeticItem>();
            equippedBySpecies[speciesName] = slots;
        }

        slots[item.Slot] = item;
        OnEquipmentChanged?.Invoke();
        return true;
    }

    CosmeticItem FindByID(string itemID)
    {
        foreach (CosmeticItem item in knownCosmetics)
            if (item != null && item.ItemID == itemID) return item;
        return null;
    }

    // ---------- Guardado ----------

    public void CaptureState(List<CosmeticStackSave> stacks, List<CosmeticEquipSave> equips)
    {
        foreach (KeyValuePair<CosmeticItem, int> pair in ownedCounts)
            if (pair.Key != null && pair.Value > 0)
                stacks.Add(new CosmeticStackSave { itemID = pair.Key.ItemID, count = pair.Value });

        foreach (KeyValuePair<string, Dictionary<CosmeticSlot, CosmeticItem>> species in equippedBySpecies)
            foreach (CosmeticItem item in species.Value.Values)
                if (item != null)
                    equips.Add(new CosmeticEquipSave { speciesName = species.Key, itemID = item.ItemID });
    }

    // TryEquip valida que haya unidades libres, así un save inconsistente no duplica ítems
    public void RestoreState(List<CosmeticStackSave> stacks, List<CosmeticEquipSave> equips)
    {
        ownedCounts.Clear();
        equippedBySpecies.Clear();

        foreach (CosmeticStackSave stack in stacks)
        {
            CosmeticItem item = FindByID(stack.itemID);
            if (item != null && stack.count > 0)
                ownedCounts[item] = Mathf.Min(stack.count, MaxUnitsPerItem);
        }

        foreach (CosmeticEquipSave equip in equips)
            TryEquip(equip.speciesName, FindByID(equip.itemID));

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
