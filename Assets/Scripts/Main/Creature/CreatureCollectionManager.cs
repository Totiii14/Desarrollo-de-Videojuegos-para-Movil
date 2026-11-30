using System;
using UnityEngine;

// La colección de mascotas: qué especies existen, cuáles ya tiene el jugador y sus stats guardados.¿
[DisallowMultipleComponent]
public class CreatureCollectionManager : MonoBehaviour
{
    [Header("Especies (en orden de desbloqueo)")]
    [SerializeField] private CreatureSpecies[] allSpecies;

    [Header("Herramientas de Desarrollo")]
    [Tooltip("Desbloquea todas las mascotas ignorando el nivel del jugador.")]
    [SerializeField] private bool unlockAllForDebug = false;

    private CreatureSaveState[] states;

    // Jugador sube de nivel y gana una mascota nueva (manda índice).
    public event Action<int> OnCreatureUnlocked;

    public int Count => allSpecies.Length;

    int PlayerLevel => PlayerProgressionManager.Instance != null ? PlayerProgressionManager.Instance.Level : 1;

    // Cuántas mascotas tiene disponibles el jugador
    public int UnlockedCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < allSpecies.Length; i++)
                if (IsUnlocked(i)) count++;
            return count;
        }
    }

    private void Awake() => EnsureInitialized();

    // Escucha cuándo llega una mascota nueva
    private void OnEnable()
    {
        if (PlayerProgressionManager.Instance != null)
            PlayerProgressionManager.Instance.OnLevelUp += HandleLevelUp;
    }

    private void OnDisable()
    {
        if (PlayerProgressionManager.Instance != null)
            PlayerProgressionManager.Instance.OnLevelUp -= HandleLevelUp;
    }

    private void HandleLevelUp(int newLevel)
    {
        if (unlockAllForDebug) return;

        int index = newLevel - 1;
        if (index < allSpecies.Length && allSpecies[index] != null)
            OnCreatureUnlocked?.Invoke(index);
    }

    // Arma la lista de stats la primera vez que se necesita
    private void EnsureInitialized()
    {
        if (states != null) return;

        states = new CreatureSaveState[allSpecies.Length];
        for (int i = 0; i < states.Length; i++)
            states[i] = CreatureSaveState.Default;

        ValidateSpecies();
    }

    private void ValidateSpecies()
    {
        for (int i = 0; i < allSpecies.Length; i++)
        {
            if (allSpecies[i] == null)
            {
                Debug.LogWarning($"[CreatureCollectionManager] Slot vacío en All Species, índice {i}.", this);
                continue;
            }

            for (int j = i + 1; j < allSpecies.Length; j++)
            {
                if (allSpecies[j] != null && allSpecies[j].speciesName == allSpecies[i].speciesName)
                    Debug.LogWarning($"[CreatureCollectionManager] Hay dos especies llamadas '{allSpecies[i].speciesName}'.", this);
            }
        }
    }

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
        if (index < 0 || index >= allSpecies.Length || allSpecies[index] == null) return false;
        return unlockAllForDebug || index < PlayerLevel;
    }

    // Los stats guardados de una especie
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
}
