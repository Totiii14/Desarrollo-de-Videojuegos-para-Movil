using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Guarda y carga toda la partida en un archivo save.json.
// Carga al arrancar el juego y guarda cuando la app se cierra o pasa a segundo plano.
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

    string SavePath => Path.Combine(Application.persistentDataPath, "save.json");

    void Awake() => Load();

    void OnApplicationQuit() => Save();

    // En el celular la app casi nunca se "cierra": por eso también se guarda al mandarla a segundo plano
    void OnApplicationPause(bool paused)
    {
        if (paused) Save();
    }

    // Junta el estado de todos los sistemas y lo escribe en el archivo
    void Save()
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

            data.creatures.Add(new CreatureEntrySave
            {
                speciesName = collection.GetName(i),
                state = collection.GetState(i)
            });
        }

        foreach (FoodType food in inventory.KnownFoodTypes)
        {
            if (food == null) continue;
            data.foodStacks.Add(new FoodStackSave { foodName = food.foodName, count = inventory.GetCount(food) });
        }

        if (cosmetics != null)
            cosmetics.CaptureState(data.cosmeticStacks, data.cosmeticEquips);

        if (dailyQuests != null)
            data.dailyQuests = dailyQuests.CaptureState();

        File.WriteAllText(SavePath, JsonUtility.ToJson(data));
    }

    // Lee el archivo (si existe) y le devuelve a cada sistema su estado.
    // Al final elige la mascota que estaba activa.
    void Load()
    {
        if (!File.Exists(SavePath)) return;

        GameSaveData data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(SavePath));

        economy.SetMoney(data.money);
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
            if (food != null) inventory.SetCount(food, stack.count);
        }

        if (cosmetics != null)
            cosmetics.RestoreState(data.cosmeticStacks, data.cosmeticEquips);

        if (dailyQuests != null)
            dailyQuests.RestoreState(data.dailyQuests);

        selector.SelectIndex(collection.IndexOfSpecies(data.activeSpeciesName));
    }

    // Click derecho sobre el componente en el Inspector para empezar una partida de cero
    [ContextMenu("Borrar Archivo Save.json")]
    void DeleteSaveFile()
    {
        if (File.Exists(SavePath))
        {
            File.Delete(SavePath);
            Debug.Log($"[SaveManager] Archivo borrado: {SavePath}");
        }
        else
        {
            Debug.Log("[SaveManager] No hay save.json para borrar.");
        }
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

    // Unidades compradas de cada cosmético y qué tiene equipado cada especie
    public List<CosmeticStackSave> cosmeticStacks = new List<CosmeticStackSave>();
    public List<CosmeticEquipSave> cosmeticEquips = new List<CosmeticEquipSave>();

    public DailyQuestSaveData dailyQuests = new DailyQuestSaveData();
}

// Los stats de una mascota de la colección (el desbloqueo no se guarda: sale del nivel del jugador)
[Serializable]
public class CreatureEntrySave
{
    public string speciesName;
    public CreatureSaveState state;
}

// Cuántas unidades hay de una comida
[Serializable]
public class FoodStackSave
{
    public string foodName;
    public int count;
}
