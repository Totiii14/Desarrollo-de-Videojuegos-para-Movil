using System;
using UnityEngine;

// La colección de mascotas: qué especies existen, cuáles ya tiene el jugador
// y los stats guardados de cada una mientras no es la mascota activa.
// Se gana una mascota nueva por cada nivel del jugador, en el orden de la lista:
// la primera ya está en el nivel 1, la segunda llega en el nivel 2, y así.
[DisallowMultipleComponent]
public class CreatureCollectionManager : MonoBehaviour
{
    [Header("Especies (en orden de desbloqueo)")]
    [SerializeField] private CreatureSpecies[] allSpecies;

    [Header("Herramientas de Desarrollo")]
    [Tooltip("Desbloquea todas las mascotas ignorando el nivel del jugador.")]
    [SerializeField] private bool unlockAllForDebug = false;

    private CreatureSaveState[] states;

    // Avisa cuando el jugador sube de nivel y gana una mascota nueva (manda su índice).
    // No salta al cargar la partida, solo al subir de nivel jugando.
    public event Action<int> OnCreatureUnlocked;

    public int Count => allSpecies.Length;

    int PlayerLevel => PlayerProgressionManager.Instance != null ? PlayerProgressionManager.Instance.Level : 1;

    // Cuántas mascotas tiene disponibles el jugador ahora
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

    // Escucha las subidas de nivel del jugador para saber cuándo llega una mascota nueva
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

    // La mascota de este nivel es la que está en la posición (nivel - 1) de la lista
    private void HandleLevelUp(int newLevel)
    {
        if (unlockAllForDebug) return;

        int index = newLevel - 1;
        if (index < allSpecies.Length && allSpecies[index] != null)
            OnCreatureUnlocked?.Invoke(index);
    }

    // Arma la lista de stats la primera vez que se necesita (el guardado puede pedirla antes del Awake)
    private void EnsureInitialized()
    {
        if (states != null) return;

        states = new CreatureSaveState[allSpecies.Length];
        for (int i = 0; i < states.Length; i++)
            states[i] = CreatureSaveState.Default;

        ValidateSpecies();
    }

    // Avisa en consola si hay huecos vacíos o especies con el mismo nombre en la lista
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

    // Busca la posición de una especie por nombre (lo usa el guardado); -1 si no existe
    public int IndexOfSpecies(string speciesName)
    {
        for (int i = 0; i < allSpecies.Length; i++)
        {
            if (allSpecies[i] != null && allSpecies[i].speciesName == speciesName)
                return i;
        }
        return -1;
    }

    // Una mascota está disponible si el jugador ya llegó a su nivel (su posición en la lista + 1)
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
