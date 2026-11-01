using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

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

    void Awake()
    {
        // Enlazar listeners UNA sola vez en Awake para evitar alocaciones de lambdas
        int count = Mathf.Min(foodTypes.Length, buyButtons.Length);
        for (int i = 0; i < count; i++)
        {
            int index = i;
            buyButtons[index].onClick.AddListener(() => Buy(index));
        }
    }

    void OnEnable()
    {
        Refresh();
        if (inventory != null) inventory.OnInventoryChanged += Refresh;
        if (economy != null) economy.OnMoneyChanged += Refresh;
        if (Progression != null) Progression.OnProgressChanged += Refresh;
    }

    void OnDisable()
    {
        if (inventory != null) inventory.OnInventoryChanged -= Refresh;
        if (economy != null) economy.OnMoneyChanged -= Refresh;
        if (Progression != null) Progression.OnProgressChanged -= Refresh;

        if (resultText != null) resultText.transform.DOKill();
    }

    void Buy(int index)
    {
        FoodType food = foodTypes[index];
        if (food == null) return;

        if (!IsUnlocked(food))
        {
            SetResultText($"Unlocks at level {food.requiredPlayerLevel}.");
            return;
        }

        if (economy.TrySpend(food.price))
        {
            inventory.Add(food, 1);
            SetResultText("");

            // Juice: Animaci�n de "Inflado/Punch" en la cantidad comprada
            if (index < ownedLabels.Length && ownedLabels[index] != null)
            {
                ownedLabels[index].transform.DOKill();
                ownedLabels[index].transform.localScale = Vector3.one;
                ownedLabels[index].transform.DOPunchScale(Vector3.one * 0.3f, 0.2f, 1);
            }
        }
        else
        {
            SetResultText("Not enough money.");
            if (resultText != null) resultText.transform.DOShakePosition(0.3f, 10f);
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

            bool unlocked = IsUnlocked(food);
            buyButtons[i].interactable = unlocked;

            if (i < nameLabels.Length) UIUtils.SetText(nameLabels[i], food.foodName);
            if (i < priceLabels.Length) UIUtils.SetText(priceLabels[i], unlocked ? food.price.ToString() : "Nv. " + food.requiredPlayerLevel);
            if (i < ownedLabels.Length) UIUtils.SetText(ownedLabels[i], inventory.GetCount(food).ToString());
        }
    }

    PlayerProgressionManager Progression => PlayerProgressionManager.Instance;

    bool IsUnlocked(FoodType food) => Progression == null || Progression.IsUnlocked(food.requiredPlayerLevel);
}