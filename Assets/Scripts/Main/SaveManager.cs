using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Guarda y carga la partida en save.json (con copia de respaldo save.bak).
// Corre después del Awake del resto de los managers, pero antes de cualquier Start.
[DefaultExecutionOrder(100)]
public class SaveManager : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private CreatureCollectionManager collection;
    [SerializeField] private CreatureSelectorController selector;
    [SerializeField] private EconomyManager economy;
    [SerializeField] private FoodInventoryManager inventory;
    [SerializeField] private CosmeticInventoryManager cosmetics;
    [SerializeField] private DailyQuestManager dailyQuests;
    [SerializeField] private PlayerProgressionManager progression;

    [Header("Autoguardado")]
    [Tooltip("Segundos entre guardados automáticos (0 = desactivado)")]
    [SerializeField] private float autoSaveInterval = 60f;

    // Si la carga falló a mitad de camino no se guarda, para no pisar el archivo con datos incompletos
    bool canSave = true;
    float nextAutoSave;

    static string SavePath => Path.Combine(Application.persistentDataPath, "save.json");
    static string BackupPath => Path.Combine(Application.persistentDataPath, "save.bak");
    static string TempPath => Path.Combine(Application.persistentDataPath, "save.tmp");

    void Awake()
    {
        Load();
        nextAutoSave = Time.unscaledTime + autoSaveInterval;
    }

    void Update()
    {
        if (autoSaveInterval <= 0f || Time.unscaledTime < nextAutoSave) return;
        nextAutoSave = Time.unscaledTime + autoSaveInterval;
        Save();
    }

    void OnApplicationQuit() => Save();

    // En el celular la app casi nunca se "cierra": se guarda al pasar a segundo plano
    void OnApplicationPause(bool paused)
    {
        if (paused) Save();
    }

    // ---------- Guardar ----------

    void Save()
    {
        if (!canSave) return;

        try
        {
            WriteSafely(JsonUtility.ToJson(CaptureState()));
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] No se pudo guardar: {e}");
        }
    }

    // Escribe a un temporal y recién después reemplaza: si se corta a mitad, el save anterior queda intacto
    static void WriteSafely(string json)
    {
        File.WriteAllText(TempPath, json);

        if (File.Exists(SavePath))
        {
            File.Copy(SavePath, BackupPath, true);
            File.Delete(SavePath);
        }
        File.Move(TempPath, SavePath);
    }

    GameSaveData CaptureState()
    {
        selector.SaveActiveState();

        var data = new GameSaveData
        {
            money = economy.Money,
            activeSpeciesName = selector.ActiveIndex >= 0 ? collection.GetName(selector.ActiveIndex) : "",
            playerLevel = progression.Level,
            playerXp = progression.Xp
        };

        for (int i = 0; i < collection.Count; i++)
        {
            if (collection.GetSpecies(i) == null) continue;
            data.creatures.Add(new CreatureEntrySave { speciesName = collection.GetName(i), state = collection.GetState(i) });
        }

        foreach (FoodType food in inventory.KnownFoodTypes)
        {
            if (food == null) continue;
            data.foodStacks.Add(new FoodStackSave { foodName = food.foodName, count = inventory.GetCount(food) });
        }

        if (cosmetics != null) cosmetics.CaptureState(data.cosmeticStacks, data.cosmeticEquips);
        if (dailyQuests != null) data.dailyQuests = dailyQuests.CaptureState();

        return data;
    }

    // ---------- Cargar ----------

    // Prueba el save principal y, si está roto, el de respaldo
    void Load()
    {
        GameSaveData data = TryRead(SavePath) ?? TryRead(BackupPath);
        if (data == null) return;

        try
        {
            ApplyState(data);
        }
        catch (Exception e)
        {
            canSave = false;
            Debug.LogError($"[SaveManager] Falló al aplicar el guardado; no se va a guardar en esta sesión: {e}");
        }
    }

    // null si no existe o está corrupto (el corrupto se aparta para no perderlo)
    static GameSaveData TryRead(string path)
    {
        if (!File.Exists(path)) return null;

        try
        {
            GameSaveData data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(path));
            if (data != null) return data;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveManager] Archivo corrupto: {path}\n{e.Message}");
        }

        File.Copy(path, path + ".corrupt", true);
        return null;
    }

    void ApplyState(GameSaveData data)
    {
        economy.SetMoney(Mathf.Max(0, data.money));
        progression.SetProgress(data.playerLevel, data.playerXp);

        foreach (CreatureEntrySave entry in data.creatures)
        {
            int index = collection.IndexOfSpecies(entry.speciesName);
            if (index < 0) continue;

            // Un save del formato anterior no trae el estado: esa mascota arranca con los valores por defecto
            collection.SetState(index, entry.state.level >= 1 ? entry.state : CreatureSaveState.Default);
        }

        foreach (FoodStackSave stack in data.foodStacks)
        {
            FoodType food = inventory.FindByName(stack.foodName);
            if (food != null) inventory.SetCount(food, Mathf.Max(0, stack.count));
        }

        if (cosmetics != null) cosmetics.RestoreState(data.cosmeticStacks, data.cosmeticEquips);
        if (dailyQuests != null) dailyQuests.RestoreState(data.dailyQuests);

        selector.SelectIndex(collection.IndexOfSpecies(data.activeSpeciesName));
    }

    // ---------- Debug ----------

    // Click derecho sobre el componente en el Inspector para empezar de cero (también corta la exploración)
    [ContextMenu("Borrar Archivo Save.json")]
    void DeleteSaveFile()
    {
        foreach (string path in new[] { SavePath, BackupPath, TempPath })
            if (File.Exists(path)) File.Delete(path);

        PlayerPrefs.DeleteKey(ExplorationUIController.EndTimeKey);
        PlayerPrefs.Save();
        canSave = false;
        Debug.Log("[SaveManager] Partida borrada. Pará el Play para empezar de cero.");
    }
}

// Todo lo que se escribe en save.json
[Serializable]
public class GameSaveData
{
    public int money;
    public string activeSpeciesName;

    public int playerLevel = 1;
    public int playerXp;

    public List<CreatureEntrySave> creatures = new List<CreatureEntrySave>();
    public List<FoodStackSave> foodStacks = new List<FoodStackSave>();

    public List<CosmeticStackSave> cosmeticStacks = new List<CosmeticStackSave>();
    public List<CosmeticEquipSave> cosmeticEquips = new List<CosmeticEquipSave>();

    public DailyQuestSaveData dailyQuests = new DailyQuestSaveData();
}

// El desbloqueo de mascotas no se guarda: sale del nivel del jugador
[Serializable]
public class CreatureEntrySave
{
    public string speciesName;
    public CreatureSaveState state;
}

[Serializable]
public class FoodStackSave
{
    public string foodName;
    public int count;
}
