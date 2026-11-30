using System.Collections.Generic;
using UnityEngine;
using TMPro;

// Tienda de cosméticos: una fila por ítem con un botón que cambia según el estado
// para la mascota activa: UNEQUIP (lo tiene puesto), EQUIP (hay unidades libres) o BUY.
public class CosmeticShopUIController : MonoBehaviour
{
    enum RowAction { Buy, Equip, Unequip }

    [Header("Referencias")]
    [SerializeField] private EconomyManager economy;
    [SerializeField] private CosmeticInventoryManager inventory;

    [Header("Filas")]
    [SerializeField] private CosmeticShopRow rowPrefab;
    [Tooltip("Content del ScrollView donde se crean las filas")]
    [SerializeField] private Transform rowsContainer;

    [Header("Textos del botón")]
    [SerializeField] private string buyText = "BUY";
    [SerializeField] private string equipText = "EQUIP";
    [SerializeField] private string unequipText = "UNEQUIP";

    [Header("Sonidos")]
    [SerializeField] private AudioClip buySound;

    [Header("UI - Otros")]
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private float resultTextDuration = 2.5f;

    readonly List<CosmeticShopRow> rows = new List<CosmeticShopRow>();

    PlayerProgressionManager Progression => PlayerProgressionManager.Instance;

    void OnEnable()
    {
        if (rows.Count == 0) BuildRows();

        Refresh();
        inventory.OnInventoryChanged += Refresh;
        inventory.OnEquipmentChanged += Refresh;
        economy.OnMoneyChanged += Refresh;
        if (Progression != null) Progression.OnProgressChanged += Refresh;
    }

    void OnDisable()
    {
        inventory.OnInventoryChanged -= Refresh;
        inventory.OnEquipmentChanged -= Refresh;
        economy.OnMoneyChanged -= Refresh;
        if (Progression != null) Progression.OnProgressChanged -= Refresh;
    }

    bool IsUnlocked(CosmeticItem item) => Progression == null || Progression.IsUnlocked(item.RequiredPlayerLevel);

    // Borra las filas de ejemplo del prefab y crea una por ítem
    void BuildRows()
    {
        foreach (CosmeticShopRow placeholder in rowsContainer.GetComponentsInChildren<CosmeticShopRow>(true))
            Destroy(placeholder.gameObject);

        foreach (CosmeticItem item in inventory.KnownCosmetics)
        {
            if (item == null) continue;

            CosmeticShopRow row = Instantiate(rowPrefab, rowsContainer);
            row.Bind(item, OnActionPressed);
            rows.Add(row);
        }
    }

    RowAction GetAction(CosmeticItem item)
    {
        if (inventory.IsEquippedOnActive(item)) return RowAction.Unequip;
        if (inventory.GetFreeCount(item) > 0) return RowAction.Equip;
        return RowAction.Buy;
    }

    void OnActionPressed(CosmeticShopRow row)
    {
        CosmeticItem item = row.Item;

        switch (GetAction(item))
        {
            case RowAction.Unequip:
                inventory.UnequipFromActive(item);
                ShowResult("Unequipped.");
                break;
            case RowAction.Equip:
                if (inventory.TryEquipOnActive(item)) ShowResult("Equipped.");
                break;
            case RowAction.Buy:
                Buy(item);
                break;
        }
    }

    void Buy(CosmeticItem item)
    {
        if (!IsUnlocked(item))
        {
            ShowResult($"Unlocks at level {item.RequiredPlayerLevel}.");
            return;
        }

        if (!inventory.CanBuyMore(item))
        {
            ShowResult("Max units reached.");
            return;
        }

        if (!economy.TrySpend(item.Price))
        {
            ShowResult("Not enough money.");
            return;
        }

        inventory.AddUnit(item);
        AudioManager.Play(buySound);

        // Se equipa sola si la mascota tiene ese slot libre; si no, queda libre para equipar después
        if (inventory.HasActiveSpecies && inventory.GetEquipped(item.Slot) == null)
        {
            inventory.TryEquipOnActive(item);
            ShowResult("Bought and equipped.");
        }
        else
        {
            ShowResult("Bought.");
        }
    }

    void ShowResult(string message) => UIUtils.ShowTemporary(resultText, message, resultTextDuration);

    // Actualiza texto del botón, precio y unidades de cada fila
    void Refresh()
    {
        int max = inventory.MaxUnitsPerItem;

        foreach (CosmeticShopRow row in rows)
        {
            CosmeticItem item = row.Item;
            int owned = inventory.GetOwnedCount(item);
            bool unlocked = IsUnlocked(item);
            bool maxed = owned >= max;
            RowAction action = GetAction(item);

            string buttonText = action == RowAction.Unequip ? unequipText
                              : action == RowAction.Equip ? equipText
                              : buyText;

            // Lo ya comprado se puede equipar aunque no llegues al nivel
            bool interactable = action == RowAction.Buy
                ? unlocked && !maxed
                : action == RowAction.Unequip || inventory.HasActiveSpecies;

            // El precio solo se muestra si la acción es comprar
            string price = action != RowAction.Buy ? ""
                         : !unlocked ? "Lv. " + item.RequiredPlayerLevel
                         : maxed ? "MAX"
                         : item.Price.ToString();

            string ownedText = owned > 0 ? $"x{owned} ({inventory.GetFreeCount(item)} free)" : "";

            row.SetState(buttonText, interactable, price, ownedText);
        }
    }
}
