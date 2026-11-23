using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

// Tienda de cosméticos. Instancia una fila (CosmeticRow) por cada item de
// CosmeticInventoryManager.KnownCosmetics marcado como "Is Purchasable In Shop".
//
// Cada fila tiene un solo botón que cambia según el estado del item para la criatura actual:
// - UNEQUIP: la criatura actual lo tiene puesto.
// - EQUIP:   hay al menos una unidad libre (comprada y sin usar por ninguna criatura).
// - BUY:     no hay unidades libres (nunca se compró o todas las copias están en otras criaturas).
public class CosmeticShopUIController : MonoBehaviour
{
    enum RowAction { Buy, Equip, Unequip }

    [Header("Referencias")]
    [SerializeField] private EconomyManager economy;
    [SerializeField] private CosmeticInventoryManager inventory;

    [Header("Filas")]
    [SerializeField] private CosmeticShopRow rowPrefab;
    [Tooltip("Content del ScrollView donde se instancian las filas.")]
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
    Coroutine clearResultCoroutine;

    void OnEnable()
    {
        if (inventory == null) inventory = CosmeticInventoryManager.Instance;
        if (economy == null) economy = FindAnyObjectByType<EconomyManager>();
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

    PlayerProgressionManager Progression => PlayerProgressionManager.Instance;

    bool IsUnlocked(CosmeticItem item) => Progression == null || Progression.IsUnlocked(item.RequiredPlayerLevel);

    void BuildRows()
    {
        if (rowPrefab == null || rowsContainer == null)
        {
            Debug.LogError("[CosmeticShopUIController] Falta asignar Row Prefab o Rows Container.", this);
            return;
        }

        // Borra filas de ejemplo que hayan quedado puestas a mano en el Content
        foreach (CosmeticShopRow placeholder in rowsContainer.GetComponentsInChildren<CosmeticShopRow>(true))
            Destroy(placeholder.gameObject);

        foreach (CosmeticItem item in inventory.KnownCosmetics)
        {
            if (item == null || !item.IsPurchasableInShop) continue;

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
        if (item == null) return;

        switch (GetAction(item))
        {
            case RowAction.Unequip:
                inventory.UnequipFromActive(item);
                SetResultText("Unequipped.");
                break;

            case RowAction.Equip:
                if (inventory.TryEquipOnActive(item))
                    SetResultText("Equipped.");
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
            SetResultText($"Unlocks at level {item.RequiredPlayerLevel}.");
            return;
        }

        if (!inventory.CanBuyMore(item))
        {
            SetResultText("Max units reached.");
            return;
        }

        if (item.CurrencyType != CurrencyType.Soft)
        {
            SetResultText("Coming Soon...");
            return;
        }

        if (!economy.TrySpend(item.Price))
        {
            SetResultText("Not enough money.");
            return;
        }

        inventory.AddUnit(item);
        AudioManager.Play(buySound);

        // Se equipa sola sólo si la criatura actual tiene ese slot libre;
        // si no, queda como unidad libre y el botón pasa a EQUIP
        if (inventory.HasActiveSpecies && inventory.GetEquipped(item.Slot) == null)
        {
            inventory.TryEquipOnActive(item);
            SetResultText("Bought and equipped.");
        }
        else
        {
            SetResultText("Bought.");
        }
    }

    void SetResultText(string message)
    {
        if (resultText == null) return;

        if (clearResultCoroutine != null)
            StopCoroutine(clearResultCoroutine);

        resultText.text = message;

        if (!string.IsNullOrEmpty(message))
            clearResultCoroutine = StartCoroutine(ClearResultTextAfterDelay());
    }

    IEnumerator ClearResultTextAfterDelay()
    {
        yield return new WaitForSeconds(resultTextDuration);
        resultText.text = "";
    }

    void Refresh()
    {
        int max = inventory.MaxUnitsPerItem;

        foreach (CosmeticShopRow row in rows)
        {
            CosmeticItem item = row.Item;
            if (item == null) continue;

            int owned = inventory.GetOwnedCount(item);
            int free = inventory.GetFreeCount(item);
            bool unlocked = IsUnlocked(item);
            bool maxed = owned >= max;
            RowAction action = GetAction(item);

            string buttonText = action == RowAction.Unequip ? unequipText
                              : action == RowAction.Equip ? equipText
                              : buyText;

            // EQUIP/UNEQUIP siempre disponibles (lo comprado sigue usable aunque cambie el nivel requerido)
            bool interactable = action == RowAction.Buy
                ? unlocked && !maxed
                : action == RowAction.Unequip || inventory.HasActiveSpecies;

            // El precio sólo tiene sentido cuando la acción es comprar
            string price = action != RowAction.Buy ? ""
                         : !unlocked ? "Nv. " + item.RequiredPlayerLevel
                         : maxed ? "MAX"
                         : item.Price.ToString();

            string ownedText = owned > 0 ? $"x{owned} ({free} free)" : "";

            row.SetState(buttonText, interactable, price, ownedText);
        }
    }
}
