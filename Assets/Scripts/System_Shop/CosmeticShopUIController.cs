using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CosmeticShopUIController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private EconomyManager economy;
    [SerializeField] private CosmeticInventoryManager inventory;

    [Header("Filas")]
    [SerializeField] private CosmeticItem[] cosmetics;
    [SerializeField] private Button[] buyButtons;
    [SerializeField] private TMP_Text[] nameLabels;
    [SerializeField] private TMP_Text[] priceLabels;
    [SerializeField] private TMP_Text[] ownedLabels;

    [Header("Sonidos")]
    [SerializeField] private AudioClip buySound;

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
        if (Progression != null) Progression.OnProgressChanged += Refresh;
    }

    void OnDisable()
    {
        inventory.OnInventoryChanged -= Refresh;
        economy.OnMoneyChanged -= Refresh;
        if (Progression != null) Progression.OnProgressChanged -= Refresh;
    }

    PlayerProgressionManager Progression => PlayerProgressionManager.Instance;

    bool IsUnlocked(CosmeticItem item) => Progression == null || Progression.IsUnlocked(item.RequiredPlayerLevel);

    void Buy(int index)
    {
        CosmeticItem item = cosmetics[index];
        if (item == null) return;

        if (inventory.IsOwned(item))
        {
            inventory.Equip(item);
            SetResultText("Equiped.");
            return;
        }

        if (!IsUnlocked(item))
        {
            SetResultText($"Unlocks at level {item.RequiredPlayerLevel}.");
            return;
        }

        if (item.CurrencyType != CurrencyType.Soft)
        {
            SetResultText("Coming Soon...");
            return;
        }

        if (economy.TrySpend(item.Price))
        {
            inventory.GrantOwnership(item);
            inventory.Equip(item);
            AudioManager.Play(buySound);
            SetResultText("");
        }
        else
        {
            SetResultText("Not enough money.");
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

            // Lo ya comprado sigue equipable aunque el requisito cambie
            bool available = inventory.IsOwned(item) || IsUnlocked(item);
            buyButtons[i].interactable = available;

            if (i < nameLabels.Length) UIUtils.SetText(nameLabels[i], item.DisplayName);
            if (i < priceLabels.Length) UIUtils.SetText(priceLabels[i], available ? item.Price.ToString() : "Nv. " + item.RequiredPlayerLevel);
            if (i < ownedLabels.Length) UIUtils.SetText(ownedLabels[i], inventory.IsOwned(item) ? "Comprado" : "");
        }
    }
}
