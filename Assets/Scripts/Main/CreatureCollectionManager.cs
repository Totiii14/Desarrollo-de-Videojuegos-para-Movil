using System;
using UnityEngine;

public class CreatureCollectionManager : MonoBehaviour
{
    [Header("Especies disponibles")]
    [SerializeField] private CreatureSpecies[] allSpecies; // El orden asignado es el orden de desbloqueo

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

        ValidateSpecies();
    }

    void ValidateSpecies()
    {
        for (int i = 0; i < allSpecies.Length; i++)
        {
            if (allSpecies[i] == null)
            {
                Debug.LogWarning($"CreatureCollectionManager: hay un slot vacio en All Species (indice {i}), se ignora.", this);
                continue;
            }

            for (int j = i + 1; j < allSpecies.Length; j++)
            {
                if (allSpecies[j] != null && allSpecies[j].speciesName == allSpecies[i].speciesName)
                {
                    Debug.LogWarning($"CreatureCollectionManager: hay dos especies con el mismo nombre '{allSpecies[i].speciesName}' en All Species - el guardado no las va a poder distinguir.", this);
                }
            }
        }
    }

    public int Count => allSpecies.Length;
    public CreatureSpecies GetSpecies(int index) => allSpecies[index];
    public string GetName(int index) => allSpecies[index] != null ? allSpecies[index].speciesName : "???";

    public int IndexOfSpecies(string speciesName)
    {
        for (int i = 0; i < allSpecies.Length; i++)
        {
            if (allSpecies[i] != null && allSpecies[i].speciesName == speciesName)
                return i;
        }
        return -1;
    }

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

    public void SetUnlocked(int index, bool value)
    {
        EnsureInitialized();
        unlocked[index] = value;
        OnCollectionChanged?.Invoke();
    }

    public bool TryUnlockNext(int playerLevel)
    {
        EnsureInitialized();
        for (int i = 0; i < unlocked.Length; i++)
        {
            if (!unlocked[i] && allSpecies[i] != null && allSpecies[i].requiredPlayerLevel <= playerLevel)
            {
                unlocked[i] = true;
                OnCollectionChanged?.Invoke();
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Nivel general más bajo que desbloquea alguna especie todavía no encontrada, o -1 si no queda ninguna.
    /// </summary>
    public int GetNextRequiredLevel()
    {
        EnsureInitialized();
        int next = -1;
        for (int i = 0; i < unlocked.Length; i++)
        {
            if (unlocked[i] || allSpecies[i] == null) continue;
            if (next < 0 || allSpecies[i].requiredPlayerLevel < next)
                next = allSpecies[i].requiredPlayerLevel;
        }
        return next;
    }
}
