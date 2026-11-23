using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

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
    PlayerProgressionManager Progression => progression != null ? progression : PlayerProgressionManager.Instance;

    void Awake()
    {
        Load();
    }

    void OnApplicationQuit() => Save();

    void OnApplicationPause(bool paused)
    {
        if (paused) Save();
    }

    public void Save()
    {
        selector.SaveActiveState();

        var data = new GameSaveData
        {
            money = economy.Money,
            activeSpeciesName = selector.ActiveIndex >= 0 ? collection.GetName(selector.ActiveIndex) : ""
        };

        for (int i = 0; i < collection.Count; i++)
        {
            if (collection.GetSpecies(i) == null) continue;

            CreatureSaveState state = collection.GetState(i);
            data.creatures.Add(new CreatureEntrySave
            {
                speciesName = collection.GetName(i),
                unlocked = collection.IsUnlocked(i),
                hunger = state.hunger,
                energy = state.energy,
                affinity = state.affinity,
                isSleeping = state.isSleeping,
                level = state.level,
                xp = state.xp
            });
        }

        foreach (FoodType food in inventory.KnownFoodTypes)
        {
            if (food == null) continue;

            data.foodStacks.Add(new FoodStackSave
            {
                foodName = food.foodName,
                count = inventory.GetCount(food)
            });
        }

        if (cosmetics != null)
            cosmetics.CaptureState(data.cosmeticStacks, data.cosmeticEquips);

        if (dailyQuests != null)
            data.dailyQuests = dailyQuests.CaptureState();

        if (Progression != null)
        {
            data.playerLevel = Progression.Level;
            data.playerXp = Progression.Xp;
        }

        File.WriteAllText(SavePath, JsonUtility.ToJson(data));
    }

    public void Load()
    {
        if (!File.Exists(SavePath)) return;

        GameSaveData data = JsonUtility.FromJson<GameSaveData>(File.ReadAllText(SavePath));

        economy.SetMoney(data.money);

        if (Progression != null)
            Progression.SetProgress(data.playerLevel, data.playerXp);

        foreach (CreatureEntrySave entry in data.creatures)
        {
            int index = collection.IndexOfSpecies(entry.speciesName);
            if (index < 0) continue;

            collection.SetUnlocked(index, entry.unlocked);
            collection.SetState(index, new CreatureSaveState
            {
                hunger = entry.hunger,
                energy = entry.energy,
                affinity = entry.affinity,
                isSleeping = entry.isSleeping,
                level = entry.level,
                xp = entry.xp
            });
        }

        foreach (FoodStackSave stack in data.foodStacks)
        {
            FoodType food = inventory.FindByName(stack.foodName);
            if (food != null)
                inventory.SetCount(food, stack.count);
        }

        if (cosmetics != null)
        {
            bool isLegacySave = data.cosmeticStacks.Count == 0 && data.ownedCosmeticIDs.Count > 0;
            if (isLegacySave)
            {
                // Save viejo: cada item comprado pasa a ser 1 unidad
                // y lo que estaba equipado (global) queda puesto en la criatura activa
                var stacks = new List<CosmeticStackSave>();
                foreach (string itemID in data.ownedCosmeticIDs)
                    stacks.Add(new CosmeticStackSave { itemID = itemID, count = 1 });

                var equips = new List<CosmeticEquipSave>();
                if (!string.IsNullOrEmpty(data.activeSpeciesName))
                {
                    foreach (string itemID in data.equippedCosmeticIDs)
                        equips.Add(new CosmeticEquipSave { speciesName = data.activeSpeciesName, itemID = itemID });
                }

                cosmetics.RestoreState(stacks, equips);
            }
            else
            {
                cosmetics.RestoreState(data.cosmeticStacks, data.cosmeticEquips);
            }
        }

        if (dailyQuests != null)
            dailyQuests.RestoreState(data.dailyQuests);

        selector.SelectIndex(collection.IndexOfSpecies(data.activeSpeciesName));
    }



    [ContextMenu("Borrar Archivo Save.json")]
    public void DeleteSaveFile()
    {
        if (File.Exists(SavePath))
        {
            File.Delete(SavePath);
            Debug.Log($"[SaveManager] Archivo borrado con éxito en: {SavePath}");
        }
        else
        {
            Debug.Log("[SaveManager] No existe archivo save.json para borrar.");
        }
    }

}

[Serializable]
public class GameSaveData
{
    public int money;
    public string activeSpeciesName;

    // NIVEL GENERAL
    public int playerLevel = 1;
    public int playerXp;

    public List<CreatureEntrySave> creatures = new List<CreatureEntrySave>();
    public List<FoodStackSave> foodStacks = new List<FoodStackSave>();

    // COSMETICOS (unidades compradas y equipamiento por especie)
    public List<CosmeticStackSave> cosmeticStacks = new List<CosmeticStackSave>();
    public List<CosmeticEquipSave> cosmeticEquips = new List<CosmeticEquipSave>();

    // Formato viejo: sólo se lee para migrar saves anteriores
    public List<string> ownedCosmeticIDs = new List<string>();
    public List<string> equippedCosmeticIDs = new List<string>();

    // MISIONES DIARIAS
    public DailyQuestSaveData dailyQuests = new DailyQuestSaveData();
}

[Serializable]
public class CreatureEntrySave
{
    public string speciesName;
    public bool unlocked;
    public float hunger;
    public float energy;
    public float affinity;
    public bool isSleeping;
    public int level;
    public float xp;
}

[Serializable]
public class FoodStackSave
{
    public string foodName;
    public int count;
}
