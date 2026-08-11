using System;
using UnityEngine;

public class CreatureCollectionManager : MonoBehaviour
{
    [Header("Especies disponibles (orden = orden de desbloqueo)")]
    [SerializeField] private CreatureSpecies[] allSpecies;

    bool[] unlocked;
    CreatureSaveState[] states;

    public event Action OnCollectionChanged;

    void Awake() => EnsureInitialized();

    void EnsureInitialized()
    {
        if (unlocked != null) return;

        unlocked = new bool[allSpecies.Length];
        states = new CreatureSaveState[allSpecies.Length];
        for (int i = 0; i < states.Length; i++)
            states[i] = CreatureSaveState.Default;

        if (allSpecies.Length > 0)
            unlocked[0] = true;
    }

    public int Count => allSpecies.Length;
    public CreatureSpecies GetSpecies(int index) => allSpecies[index];
    public string GetName(int index) => allSpecies[index].speciesName;

    public bool IsUnlocked(int index)
    {
        EnsureInitialized();
        return unlocked[index];
    }

    public CreatureSaveState GetState(int index)
    {
        EnsureInitialized();
        return states[index];
    }

    public void SetState(int index, CreatureSaveState state)
    {
        EnsureInitialized();
        states[index] = state;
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
