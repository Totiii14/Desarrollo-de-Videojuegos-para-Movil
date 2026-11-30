using System;
using UnityEngine;

// La plata del jugador. Avisa cada vez que cambia para que la UI se actualice.
public class EconomyManager : MonoBehaviour
{
    [SerializeField] private int startingMoney = 50;

    int money;
    bool initialized;

    public event Action OnMoneyChanged;

    public int Money => money;

    void Awake() => EnsureInitialized();

    // Arranca con la plata inicial. Lo llaman todos los métodos porque el guardado
    // puede cargar la plata antes de que corra el Awake de este script.
    void EnsureInitialized()
    {
        if (initialized) return;
        money = startingMoney;
        initialized = true;
    }

    // Suma plata (premios de minijuegos, misiones, exploración)
    public void Add(int amount)
    {
        EnsureInitialized();
        money += amount;
        OnMoneyChanged?.Invoke();
    }

    // Intenta pagar algo: si no alcanza devuelve false y no descuenta nada
    public bool TrySpend(int amount)
    {
        EnsureInitialized();
        if (money < amount) return false;

        money -= amount;
        OnMoneyChanged?.Invoke();
        QuestEvents.Report(QuestEventType.SpendCoins, amount);
        return true;
    }

    // Pisa la plata con la del archivo de guardado
    public void SetMoney(int value)
    {
        EnsureInitialized();
        money = value;
        OnMoneyChanged?.Invoke();
    }
}
