using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FoodInventoryUI : MonoBehaviour
{
    [Header("Dependencias")]
    [SerializeField] private FoodInventoryManager inventoryManager;
    [SerializeField] private FoodDragMediator dragMediator;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private Transform contentRoot;

    [Header("Prefabs")]
    [SerializeField] private FoodSlotUI slotPrefab;

    private readonly List<FoodSlotUI> _activeSlots = new List<FoodSlotUI>(16);

    private void Start()
    {
        BuildInventoryUI();
    }

    private void OnEnable()
    {
        if (inventoryManager != null)
            inventoryManager.OnInventoryChanged += RefreshAllSlots;
    }

    private void OnDisable()
    {
        if (inventoryManager != null)
            inventoryManager.OnInventoryChanged -= RefreshAllSlots;
    }

    public void BuildInventoryUI()
    {
        if (inventoryManager == null || slotPrefab == null || contentRoot == null)
        {
            Debug.LogError("[FoodInventoryUI] Dependencias no asignadas en el Inspector.", this);
            return;
        }

        // Limpiar cualquier slot previo colocado manualmente o por error en la escena
        for (int i = contentRoot.childCount - 1; i >= 0; i--)
        {
            Destroy(contentRoot.GetChild(i).gameObject);
        }
        _activeSlots.Clear();

        IReadOnlyList<FoodType> knownFoods = inventoryManager.KnownFoodTypes;
        if (knownFoods == null || knownFoods.Count == 0)
        {
            Debug.LogWarning("[FoodInventoryUI] KnownFoodTypes está vacío en FoodInventoryManager.", this);
            return;
        }

        for (int i = 0; i < knownFoods.Count; i++)
        {
            FoodType food = knownFoods[i];
            if (food == null) continue;

            if (food.icon == null)
            {
                Debug.LogWarning($"[FoodInventoryUI] El FoodType '{food.foodName}' no tiene asignado un Sprite en su campo 'icon'.", food);
            }

            FoodSlotUI slotInstance = Instantiate(slotPrefab, contentRoot);

            // Inyectar ScrollRect para reenvío de eventos
            slotInstance.DragDispatcher.SetParentScrollRect(scrollRect);

            // Vincular datos
            int stock = inventoryManager.GetCount(food);
            slotInstance.Bind(food, stock);

            // Registrar en el mediador de World Space
            if (dragMediator != null)
            {
                dragMediator.RegisterSlot(slotInstance);
            }

            _activeSlots.Add(slotInstance);
        }
    }

    private void RefreshAllSlots()
    {
        for (int i = 0; i < _activeSlots.Count; i++)
        {
            FoodSlotUI slot = _activeSlots[i];
            if (slot != null && slot.CurrentFood != null)
            {
                slot.RefreshStock(inventoryManager.GetCount(slot.CurrentFood));
            }
        }
    }
}