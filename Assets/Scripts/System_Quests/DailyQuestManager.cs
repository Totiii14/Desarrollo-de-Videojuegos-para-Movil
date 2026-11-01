using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public class DailyQuestManager : MonoBehaviour
{
    [Header("Misiones")]
    [SerializeField] private QuestDefinition[] questPool;
    [Min(1), SerializeField] private int dailyQuestCount = 3;

    [Header("Reinicio diario (hora local del dispositivo, 0-23)")]
    [Range(0, 23), SerializeField] private int resetHour = 0;

    [Header("Referencias para entregar recompensas")]
    [SerializeField] private EconomyManager economy;
    [SerializeField] private FoodInventoryManager foodInventory;

    [Header("Anuncios (opcional)")]
    [SerializeField] private RewardedAdProvider adProvider;
    [Min(1), SerializeField] private int adRewardMultiplier = 2;

    public class ActiveQuest
    {
        public QuestDefinition Definition;
        public int Progress;
        public bool Claimed;

        public bool IsCompleted => Progress >= Definition.TargetAmount;
        public float Fraction => Mathf.Clamp01(Progress / (float)Definition.TargetAmount);
    }

    readonly List<ActiveQuest> quests = new List<ActiveQuest>();
    string currentDayKey;
    bool initialized;
    bool adInProgress;
    float nextDayCheckTime;

    public event Action OnQuestsChanged;
    public event Action OnQuestClaimed;

    public IReadOnlyList<ActiveQuest> Quests => quests;
    public int AdRewardMultiplier => adRewardMultiplier;
    public bool IsAdAvailable => adProvider != null && adProvider.IsReady && !adInProgress;

    DateTime LogicalToday => DateTime.Now.AddHours(-resetHour).Date;

    public TimeSpan TimeUntilReset
    {
        get
        {
            DateTime now = DateTime.Now;
            DateTime next = now.Date.AddHours(resetHour);
            if (next <= now) next = next.AddDays(1);
            return next - now;
        }
    }

    void Awake() => EnsureInitialized();

    void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;
        CheckDayRollover();
    }

    void OnEnable()
    {
        QuestEvents.OnReported += HandleReported;
    }

    void OnDisable()
    {
        QuestEvents.OnReported -= HandleReported;
    }

    void Update()
    {
        if (Time.unscaledTime < nextDayCheckTime) return;
        nextDayCheckTime = Time.unscaledTime + 1f;
        CheckDayRollover();
    }

    void OnApplicationPause(bool paused)
    {
        if (!paused) 
            CheckDayRollover();
    }

    void CheckDayRollover()
    {
        DateTime today = LogicalToday;
        string key = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (key == currentDayKey) return;

        currentDayKey = key;
        RollQuests(today);
        OnQuestsChanged?.Invoke();
    }

    void RollQuests(DateTime day)
    {
        quests.Clear();
        adInProgress = false;

        var candidates = new List<QuestDefinition>();
        if (questPool != null)
        {
            foreach (QuestDefinition def in questPool)
            {
                if (def != null && !candidates.Contains(def))
                    candidates.Add(def);
            }
        }

        var rng = new System.Random(day.Year * 10000 + day.Month * 100 + day.Day);
        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
        }

        var usedTypes = new HashSet<QuestEventType>();
        var picked = new List<QuestDefinition>();
        foreach (QuestDefinition def in candidates)
        {
            if (picked.Count >= dailyQuestCount) break;
            if (usedTypes.Add(def.EventType)) 
                picked.Add(def);
        }
        foreach (QuestDefinition def in candidates)
        {
            if (picked.Count >= dailyQuestCount) break;
            if (!picked.Contains(def)) 
                picked.Add(def);
        }

        foreach (QuestDefinition def in picked)
            quests.Add(new ActiveQuest { Definition = def });
    }

    void HandleReported(QuestEventType type, string key, int amount)
    {
        bool changed = false;

        foreach (ActiveQuest quest in quests)
        {
            if (quest.Claimed || quest.IsCompleted) continue;

            QuestDefinition def = quest.Definition;
            if (def.EventType != type) continue;
            if (!string.IsNullOrEmpty(def.FilterKey) && def.FilterKey != key) continue;

            quest.Progress = Mathf.Min(def.TargetAmount, quest.Progress + amount);
            changed = true;
        }

        if (changed) 
            OnQuestsChanged?.Invoke();
    }

    bool IsClaimable(ActiveQuest quest) => quest != null && quest.IsCompleted && !quest.Claimed;

    public bool TryClaim(int index)
    {
        if (index < 0 || index >= quests.Count) return false;
        return ClaimQuest(quests[index], 1);
    }

    public void ClaimWithAd(int index)
    {
        if (index < 0 || index >= quests.Count) return;
        if (!IsAdAvailable) return;

        ActiveQuest quest = quests[index];
        if (!IsClaimable(quest)) return;

        adInProgress = true;
        adProvider.Show(success =>
        {
            adInProgress = false;
            if (success && quests.Contains(quest))
                ClaimQuest(quest, adRewardMultiplier);
        });
    }

    bool ClaimQuest(ActiveQuest quest, int multiplier)
    {
        if (!IsClaimable(quest)) return false;

        quest.Claimed = true;

        foreach (QuestReward reward in quest.Definition.Rewards)
        {
            if (reward != null)
                Grant(reward, multiplier);
        }

        OnQuestClaimed?.Invoke();
        OnQuestsChanged?.Invoke();
        return true;
    }

    void Grant(QuestReward reward, int multiplier)
    {
        int total = reward.amount * multiplier;

        switch (reward.type)
        {
            case QuestRewardType.Coins:
                if (economy != null) 
                    economy.Add(total);
                break;
            case QuestRewardType.Food:
                if (foodInventory != null && reward.food != null) 
                    foodInventory.Add(reward.food, total);
                break;
        }
    }

    public DailyQuestSaveData CaptureState()
    {
        EnsureInitialized();

        var data = new DailyQuestSaveData { dayKey = currentDayKey };
        foreach (ActiveQuest quest in quests)
        {
            data.quests.Add(new QuestProgressSave
            {
                questID = quest.Definition.ID,
                progress = quest.Progress,
                claimed = quest.Claimed
            });
        }
        return data;
    }

    public void RestoreState(DailyQuestSaveData data)
    {
        EnsureInitialized();
        CheckDayRollover();

        if (data == null || data.dayKey != currentDayKey) return;

        quests.Clear();
        foreach (QuestProgressSave saved in data.quests)
        {
            QuestDefinition def = FindInPool(saved.questID);
            if (def == null) continue;

            quests.Add(new ActiveQuest
            {
                Definition = def,
                Progress = Mathf.Clamp(saved.progress, 0, def.TargetAmount),
                Claimed = saved.claimed
            });
        }

        if (quests.Count == 0) 
            RollQuests(LogicalToday);

        OnQuestsChanged?.Invoke();
    }

    QuestDefinition FindInPool(string questID)
    {
        if (questPool == null) return null;

        foreach (QuestDefinition def in questPool)
        {
            if (def != null && def.ID == questID) return def;
        }
        return null;
    }
}

[Serializable]
public class DailyQuestSaveData
{
    public string dayKey;
    public List<QuestProgressSave> quests = new List<QuestProgressSave>();
}

[Serializable]
public class QuestProgressSave
{
    public string questID;
    public int progress;
    public bool claimed;
}
