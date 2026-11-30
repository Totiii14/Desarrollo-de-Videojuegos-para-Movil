using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

// Tienda de comida: una fila por comida con nombre, precio, cantidad y botón de compra
public class ShopUIController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private EconomyManager economy;
    [SerializeField] private FoodInventoryManager inventory;

    [Header("Filas")]
    [SerializeField] private FoodType[] foodTypes;
    [SerializeField] private Button[] buyButtons;
    [SerializeField] private TMP_Text[] nameLabels;
    [SerializeField] private TMP_Text[] priceLabels;
    [SerializeField] private TMP_Text[] ownedLabels;

    [Header("Sonidos")]
    [SerializeField] private AudioClip buySound;

    [Header("UI - Otros")]
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private float resultTextDuration = 2.5f;

    PlayerProgressionManager Progression => PlayerProgressionManager.Instance;

    void Awake()
    {
        for (int i = 0; i < RowCount; i++)
        {
            int index = i;
            buyButtons[index].onClick.AddListener(() => Buy(index));
        }
    }

    void OnEnable()
    {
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
        if (resultText != null) resultText.transform.DOKill();
    }

    int RowCount => Mathf.Min(foodTypes.Length, buyButtons.Length);

    bool IsUnlocked(FoodType food) => Progression == null || Progression.IsUnlocked(food.requiredPlayerLevel);

    void Buy(int index)
    {
        FoodType food = foodTypes[index];
        if (food == null) return;

        if (!IsUnlocked(food))
        {
            ShowResult($"Unlocks at level {food.requiredPlayerLevel}.");
            return;
        }

        if (!economy.TrySpend(food.price))
        {
            ShowResult("Not enough money.");
            if (resultText != null) resultText.transform.DOShakePosition(0.3f, 10f);
            return;
        }

        inventory.Add(food, 1);
        AudioManager.Play(buySound);
        ShowResult("");

        // Rebote en la cantidad comprada
        if (index < ownedLabels.Length && ownedLabels[index] != null)
        {
            Transform owned = ownedLabels[index].transform;
            owned.DOKill();
            owned.localScale = Vector3.one;
            owned.DOPunchScale(Vector3.one * 0.3f, 0.2f, 1);
        }
    }

    void ShowResult(string message) => UIUtils.ShowTemporary(resultText, message, resultTextDuration);

    // Actualiza cada fila; si no llega al nivel muestra "Lv. X" en vez del precio
    void Refresh()
    {
        for (int i = 0; i < RowCount; i++)
        {
            FoodType food = foodTypes[i];
            if (food == null) continue;

            bool unlocked = IsUnlocked(food);
            buyButtons[i].interactable = unlocked;

            if (i < nameLabels.Length) UIUtils.SetText(nameLabels[i], food.foodName);
            if (i < priceLabels.Length) UIUtils.SetText(priceLabels[i], unlocked ? food.price.ToString() : "Lv. " + food.requiredPlayerLevel);
            if (i < ownedLabels.Length) UIUtils.SetText(ownedLabels[i], inventory.GetCount(food).ToString());
        }
    }
}
