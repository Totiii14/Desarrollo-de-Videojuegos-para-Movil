using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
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
    private bool _isInitialized;

    private void Awake()
    {
        if (inventoryManager == null)
            inventoryManager = Object.FindAnyObjectByType<FoodInventoryManager>();
    }

    private void OnEnable()
    {
        if (inventoryManager != null)
            inventoryManager.OnInventoryChanged += RefreshAllSlots;

        // Si ya fue construido previamente, sincroniza el stock al volver a entrar a la habitación
        if (_isInitialized)
        {
            RefreshAllSlots();
        }
        else
        {
            BuildInventoryUI();
        }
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

        // Limpiar slots residuales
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

            if (scrollRect != null && slotInstance.DragDispatcher != null)
            {
                slotInstance.DragDispatcher.SetParentScrollRect(scrollRect);
            }

            int stock = inventoryManager.GetCount(food);
            slotInstance.Bind(food, stock);

            if (dragMediator != null)
            {
                dragMediator.RegisterSlot(slotInstance);
            }

            _activeSlots.Add(slotInstance);
        }

        _isInitialized = true;
    }

    private void RefreshAllSlots()
    {
        if (!_isInitialized || inventoryManager == null) return;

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