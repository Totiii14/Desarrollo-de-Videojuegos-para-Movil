using System;
using System.Collections.Generic;
using UnityEngine;

public class FoodInventoryManager : MonoBehaviour
{
    [Header("Comidas que se pueden tener/comprar")]
    [SerializeField] private FoodType[] knownFoodTypes;

    Dictionary<FoodType, int> counts;

    public event Action OnInventoryChanged;

    public IReadOnlyList<FoodType> KnownFoodTypes => knownFoodTypes;

    void Awake() => EnsureInitialized();

    void EnsureInitialized()
    {
        if (counts != null) return;

        counts = new Dictionary<FoodType, int>();
        foreach (var food in knownFoodTypes)
        {
            if (food == null)
            {
                continue;
            }
            counts[food] = 0;
        }
    }

    public int GetCount(FoodType food)
    {
        if (food == null) return 0;
        EnsureInitialized();
        return counts.TryGetValue(food, out int count) ? count : 0;
    }

    public void Add(FoodType food, int amount)
    {
        if (food == null) return;
        EnsureInitialized();
        counts[food] = GetCount(food) + amount;
        OnInventoryChanged?.Invoke();
    }

    public bool TryConsume(FoodType food)
    {
        if (food == null) return false;
        EnsureInitialized();
        if (GetCount(food) <= 0) return false;
        counts[food]--;
        OnInventoryChanged?.Invoke();
        return true;
    }

    public void SetCount(FoodType food, int count)
    {
        if (food == null) return;
        EnsureInitialized();
        counts[food] = count;
        OnInventoryChanged?.Invoke();
    }

    public FoodType FindByName(string foodName)
    {
        foreach (var food in knownFoodTypes)
        {
            if (food != null && food.foodName == foodName)
                return food;
        }
        return null;
    }
}
