using System;
using System.Collections.Generic;
using UnityEngine;

// Cuánta comida de cada tipo tiene el jugador. Avisa cada vez que cambia
// para que la lista de comida y la tienda se actualicen.
public class FoodInventoryManager : MonoBehaviour
{
    [Header("Comidas que se pueden tener/comprar")]
    [SerializeField] private FoodType[] knownFoodTypes;

    Dictionary<FoodType, int> counts;

    public event Action OnInventoryChanged;

    public IReadOnlyList<FoodType> KnownFoodTypes => knownFoodTypes;

    void Awake() => EnsureInitialized();

    // Arranca todas las comidas en 0. Lo llaman todos los métodos porque el guardado
    // puede cargar el inventario antes de que corra el Awake de este script.
    void EnsureInitialized()
    {
        if (counts != null) return;

        counts = new Dictionary<FoodType, int>();
        foreach (FoodType food in knownFoodTypes)
            if (food != null) counts[food] = 0;
    }

    public int GetCount(FoodType food)
    {
        if (food == null) return 0;
        EnsureInitialized();
        return counts.TryGetValue(food, out int count) ? count : 0;
    }

    // Suma unidades (al comprar o como premio de misión)
    public void Add(FoodType food, int amount)
    {
        if (food == null) return;
        EnsureInitialized();
        counts[food] = GetCount(food) + amount;
        OnInventoryChanged?.Invoke();
    }

    // Gasta una unidad; devuelve false si no quedaba ninguna
    public bool TryConsume(FoodType food)
    {
        if (GetCount(food) <= 0) return false;

        counts[food]--;
        OnInventoryChanged?.Invoke();
        return true;
    }

    // Pisa la cantidad con la del archivo de guardado
    public void SetCount(FoodType food, int count)
    {
        if (food == null) return;
        EnsureInitialized();
        counts[food] = count;
        OnInventoryChanged?.Invoke();
    }

    // Busca una comida por nombre (lo usa el guardado); null si no existe
    public FoodType FindByName(string foodName)
    {
        foreach (FoodType food in knownFoodTypes)
            if (food != null && food.foodName == foodName) return food;
        return null;
    }
}
