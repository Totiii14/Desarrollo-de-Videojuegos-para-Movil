using System;
using UnityEngine;

[DisallowMultipleComponent]
public class CreatureCollectionManager : MonoBehaviour
{
    [Header("Especies Disponibles")]
    [SerializeField] private CreatureSpecies[] allSpecies;

    [Header("Herramientas de Desarrollo")]
    [Tooltip("Fuerza el desbloqueo de todas las mascotas ignorando niveles y datos de guardado.")]
    [SerializeField] private bool unlockAllForDebug = true;

    private bool[] unlocked;
    private CreatureSaveState[] states;

    public event Action OnCollectionChanged;

    private void Awake() => EnsureInitialized();

    public void EnsureInitialized()
    {
        if (unlocked != null) return;

        unlocked = new bool[allSpecies.Length];
        states = new CreatureSaveState[allSpecies.Length];

        for (int i = 0; i < states.Length; i++)
            states[i] = CreatureSaveState.Default;

        if (unlockAllForDebug)
        {
            for (int i = 0; i < unlocked.Length; i++)
                unlocked[i] = true;
        }
        else if (allSpecies.Length > 0)
        {
            unlocked[0] = true;
        }

        ValidateSpecies();
    }

    private void ValidateSpecies()
    {
        for (int i = 0; i < allSpecies.Length; i++)
        {
            if (allSpecies[i] == null)
            {
                Debug.LogWarning($"[CreatureCollectionManager] Slot nulo en All Species en el índice {i}.", this);
                continue;
            }

            for (int j = i + 1; j < allSpecies.Length; j++)
            {
                if (allSpecies[j] != null && allSpecies[j].speciesName == allSpecies[i].speciesName)
                {
                    Debug.LogWarning($"[CreatureCollectionManager] Especies duplicadas con nombre '{allSpecies[i].speciesName}'.", this);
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
        if (unlockAllForDebug) return true;
        return index >= 0 && index < unlocked.Length && unlocked[index];
    }

    public CreatureSaveState GetState(int index)
    {
        EnsureInitialized();
        return states[index];
    }

    public void SetState(int index, CreatureSaveState state)
    {
        EnsureInitialized();
        if (index >= 0 && index < states.Length)
            states[index] = state;
    }

    public void SetUnlocked(int index, bool value)
    {
        EnsureInitialized();
        if (index >= 0 && index < unlocked.Length)
        {
            unlocked[index] = value;
            OnCollectionChanged?.Invoke();
        }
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