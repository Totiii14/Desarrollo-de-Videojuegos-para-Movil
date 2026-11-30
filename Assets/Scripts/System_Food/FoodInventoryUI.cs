using System.Collections.Generic;
using UnityEngine;

// La lista de comida y mantiene actualizada cantidades
[DisallowMultipleComponent]
public class FoodInventoryUI : MonoBehaviour
{
    [Header("Dependencias")]
    [SerializeField] private FoodInventoryManager inventoryManager;
    [SerializeField] private FoodDragMediator dragMediator;
    [SerializeField] private Transform contentRoot;

    [Header("Prefabs")]
    [SerializeField] private FoodSlotUI slotPrefab;

    private readonly List<FoodSlotUI> slots = new List<FoodSlotUI>();
    private bool isBuilt;

    // arma la lista
    private void OnEnable()
    {
        inventoryManager.OnInventoryChanged += RefreshAllSlots;

        if (isBuilt) RefreshAllSlots();
        else BuildSlots();
    }

    private void OnDisable()
    {
        inventoryManager.OnInventoryChanged -= RefreshAllSlots;
    }

    // crea un slot por comida, ya conectado al arrastre
    private void BuildSlots()
    {
        for (int i = contentRoot.childCount - 1; i >= 0; i--)
            Destroy(contentRoot.GetChild(i).gameObject);
        slots.Clear();

        foreach (FoodType food in inventoryManager.KnownFoodTypes)
        {
            if (food == null) continue;

            FoodSlotUI slot = Instantiate(slotPrefab, contentRoot);
            slot.Bind(food, inventoryManager.GetCount(food));
            dragMediator.RegisterSlot(slot);
            slots.Add(slot);
        }

        isBuilt = true;
    }

    private void RefreshAllSlots()
    {
        foreach (FoodSlotUI slot in slots)
            if (slot != null) slot.RefreshStock(inventoryManager.GetCount(slot.CurrentFood));
    }
}
