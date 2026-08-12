using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopUIController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private EconomyManager economy;
    [SerializeField] private FoodInventoryManager inventory;

    [Header("Filas (mismo indice = misma comida)")]
    [SerializeField] private FoodType[] foodTypes;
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
        int count = Mathf.Min(foodTypes.Length, buyButtons.Length);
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
        FoodType food = foodTypes[index];
        if (food == null) return;

        if (economy.TrySpend(food.price))
        {
            inventory.Add(food, 1);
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
        int count = Mathf.Min(foodTypes.Length, buyButtons.Length);
        for (int i = 0; i < count; i++)
        {
            FoodType food = foodTypes[i];
            if (food == null) continue;

            if (i < nameLabels.Length) UIUtils.SetText(nameLabels[i], food.foodName);
            if (i < priceLabels.Length) UIUtils.SetText(priceLabels[i], food.price.ToString());
            if (i < ownedLabels.Length) UIUtils.SetText(ownedLabels[i], inventory.GetCount(food).ToString());
        }
    }
}
