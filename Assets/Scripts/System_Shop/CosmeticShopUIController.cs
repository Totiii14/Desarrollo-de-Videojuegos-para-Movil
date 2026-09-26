using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CosmeticShopUIController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private EconomyManager economy;
    [SerializeField] private CosmeticInventoryManager inventory;

    [Header("Filas (mismo indice = mismo cosmético)")]
    [SerializeField] private CosmeticItem[] cosmetics;
    [SerializeField] private Button[] buyButtons;
    [SerializeField] private TMP_Text[] nameLabels;
    [SerializeField] private TMP_Text[] priceLabels;
    [SerializeField] private TMP_Text[] ownedLabels;

    [Header("UI - Otros")]
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private float resultTextDuration = 2.5f;

    Coroutine clearResultCoroutine;

    void OnEnable()
    {
        int count = Mathf.Min(cosmetics.Length, buyButtons.Length);
        for (int i = 0; i < count; i++)
        {
            int index = i;
            buyButtons[index].onClick.RemoveAllListeners();
            buyButtons[index].onClick.AddListener(() => Buy(index));
        }

        Refresh();
        inventory.OnInventoryChanged += Refresh;
        economy.OnMoneyChanged += Refresh;
    }

    void OnDisable()
    {
        inventory.OnInventoryChanged -= Refresh;
        economy.OnMoneyChanged -= Refresh;
    }

    void Buy(int index)
    {
        CosmeticItem item = cosmetics[index];
        if (item == null) return;

        if (inventory.IsOwned(item))
        {
            inventory.Equip(item);
            SetResultText("Equipado.");
            return;
        }

        if (item.CurrencyType != CurrencyType.Soft)
        {
            SetResultText("Disponible próximamente.");
            return;
        }

        if (economy.TrySpend(item.Price))
        {
            inventory.GrantOwnership(item);
            inventory.Equip(item);
            SetResultText("");
        }
        else
        {
            SetResultText("No te alcanza la plata.");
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
        int count = Mathf.Min(cosmetics.Length, buyButtons.Length);
        for (int i = 0; i < count; i++)
        {
            CosmeticItem item = cosmetics[i];
            if (item == null) continue;

            if (i < nameLabels.Length) UIUtils.SetText(nameLabels[i], item.DisplayName);
            if (i < priceLabels.Length) UIUtils.SetText(priceLabels[i], item.Price.ToString());
            if (i < ownedLabels.Length) UIUtils.SetText(ownedLabels[i], inventory.IsOwned(item) ? "Comprado" : "");
        }
    }
}
