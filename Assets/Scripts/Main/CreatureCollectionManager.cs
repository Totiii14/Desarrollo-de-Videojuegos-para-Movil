using System;
using UnityEngine;

public class CreatureCollectionManager : MonoBehaviour
{
    [SerializeField] private string[] creatureNames = { "Placeholder"};

    bool[] unlocked;

    public event Action OnCollectionChanged;

    void Awake() => EnsureInitialized();

    void EnsureInitialized()
    {
        if (unlocked != null) return;
        unlocked = new bool[creatureNames.Length];
        unlocked[0] = true;
    }

    public int Count => creatureNames.Length;
    public string GetName(int index) => creatureNames[index];

    public bool IsUnlocked(int index)
    {
        EnsureInitialized();
        return unlocked[index];
    }

    public bool TryUnlockNext()
    {
        EnsureInitialized();
        for (int i = 0; i < unlocked.Length; i++)
        {
            if (!unlocked[i])
            {
                unlocked[i] = true;
                OnCollectionChanged?.Invoke();
                return true;
            }
        }
        return false;
    }
}
