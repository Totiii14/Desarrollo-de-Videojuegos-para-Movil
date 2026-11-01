using System;
using UnityEngine;

public class EconomyManager : MonoBehaviour
{
    [SerializeField] private int startingMoney = 50;

    int money;
    bool initialized;

    public event Action OnMoneyChanged;

    public int Money => money;

    void Awake() => EnsureInitialized();

    void EnsureInitialized()
    {
        if (initialized) return;
        money = startingMoney;
        initialized = true;
    }

    public void Add(int amount)
    {
        EnsureInitialized();
        money += amount;
        OnMoneyChanged?.Invoke();
    }

    public bool TrySpend(int amount)
    {
        EnsureInitialized();
        if (money < amount) return false;
        money -= amount;
        OnMoneyChanged?.Invoke();
        QuestEvents.Report(QuestEventType.SpendCoins, amount);
        return true;
    }

    public void SetMoney(int value)
    {
        EnsureInitialized();
        money = value;
        OnMoneyChanged?.Invoke();
    }
}
