using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Elige las misiones del día, cuenta su progreso y entrega las recompensas
public class DailyQuestManager : MonoBehaviour
{
    [Header("Misiones")]
    [SerializeField] private QuestDefinition[] questPool;
    [Min(1), SerializeField] private int dailyQuestCount = 3;

    [Header("Reinicio diario (hora local, 0-23)")]
    [Range(0, 23), SerializeField] private int resetHour = 0;

    [Header("Recompensas")]
    [SerializeField] private EconomyManager economy;
    [SerializeField] private FoodInventoryManager foodInventory;

    [Header("Anuncios")]
    [SerializeField] private RewardedAdProvider adProvider;
    [Min(1), SerializeField] private int adRewardMultiplier = 2;

    public class ActiveQuest
    {
        public QuestDefinition Definition;
        public int Progress;
        public bool Claimed;

        public bool IsCompleted => Progress >= Definition.TargetAmount;
        public bool CanClaim => IsCompleted && !Claimed;
        public float Fraction => Mathf.Clamp01(Progress / (float)Definition.TargetAmount);
    }

    readonly List<ActiveQuest> quests = new List<ActiveQuest>();
    string currentDayKey;
    bool adInProgress;
    float nextDayCheckTime;

    public event Action OnQuestsChanged;
    public event Action OnQuestClaimed;

    public IReadOnlyList<ActiveQuest> Quests => quests;
    public bool IsAdAvailable => adProvider != null && adProvider.IsReady && !adInProgress;

    // El "día" arranca a la hora de reinicio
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

    // El guardado puede restaurar antes del Awake, por eso CheckDayRollover se llama desde varios lados
    void Awake() => CheckDayRollover();

    void OnEnable() => QuestEvents.OnReported += HandleReported;
    void OnDisable() => QuestEvents.OnReported -= HandleReported;

    // Revisa una vez por segundo si cambió el día
    void Update()
    {
        if (Time.unscaledTime < nextDayCheckTime) return;
        nextDayCheckTime = Time.unscaledTime + 1f;
        CheckDayRollover();
    }

    void OnApplicationPause(bool paused)
    {
        if (!paused) CheckDayRollover();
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

    // Mezcla el pool con una semilla del día (mismo día = mismas misiones),
    // priorizando misiones de tipos distintos
    void RollQuests(DateTime day)
    {
        quests.Clear();
        adInProgress = false;

        var candidates = new List<QuestDefinition>();
        foreach (QuestDefinition def in questPool)
            if (def != null && !candidates.Contains(def)) candidates.Add(def);

        var rng = new System.Random(day.Year * 10000 + day.Month * 100 + day.Day);
        for (int i = candidates.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (candidates[i], candidates[j]) = (candidates[j], candidates[i]);
        }

        var usedTypes = new HashSet<QuestEventType>();
        var picked = new List<QuestDefinition>();
        foreach (QuestDefinition def in candidates)
            if (picked.Count < dailyQuestCount && usedTypes.Add(def.EventType)) picked.Add(def);
        foreach (QuestDefinition def in candidates)
            if (picked.Count < dailyQuestCount && !picked.Contains(def)) picked.Add(def);

        foreach (QuestDefinition def in picked)
            quests.Add(new ActiveQuest { Definition = def });
    }

    void HandleReported(QuestEventType type, string key, int amount)
    {
        bool changed = false;

        foreach (ActiveQuest quest in quests)
        {
            QuestDefinition def = quest.Definition;
            if (quest.IsCompleted || def.EventType != type) continue;
            if (!string.IsNullOrEmpty(def.FilterKey) && def.FilterKey != key) continue;

            quest.Progress = Mathf.Min(def.TargetAmount, quest.Progress + amount);
            changed = true;
        }

        if (changed) OnQuestsChanged?.Invoke();
    }

    public void TryClaim(int index)
    {
        if (index >= 0 && index < quests.Count) Claim(quests[index], 1);
    }

    // Muestra un anuncio y, si lo ve entero, multiplica la recompensa
    public void ClaimWithAd(int index)
    {
        if (index < 0 || index >= quests.Count || !IsAdAvailable) return;

        ActiveQuest quest = quests[index];
        if (!quest.CanClaim) return;

        adInProgress = true;
        adProvider.Show(success =>
        {
            adInProgress = false;
            if (success && quests.Contains(quest)) Claim(quest, adRewardMultiplier);
        });
    }

    void Claim(ActiveQuest quest, int multiplier)
    {
        if (!quest.CanClaim) return;
        quest.Claimed = true;

        foreach (QuestReward reward in quest.Definition.Rewards)
        {
            int total = reward.amount * multiplier;
            if (reward.type == QuestRewardType.Coins) economy.Add(total);
            else if (reward.food != null) foodInventory.Add(reward.food, total);
        }

        OnQuestClaimed?.Invoke();
        OnQuestsChanged?.Invoke();
    }

    public DailyQuestSaveData CaptureState()
    {
        CheckDayRollover();

        var data = new DailyQuestSaveData { dayKey = currentDayKey };
        foreach (ActiveQuest quest in quests)
            data.quests.Add(new QuestProgressSave { questID = quest.Definition.ID, progress = quest.Progress, claimed = quest.Claimed });
        return data;
    }

    // Solo restaura si el guardado es de hoy; si no, quedan las misiones nuevas
    public void RestoreState(DailyQuestSaveData data)
    {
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

        if (quests.Count == 0) RollQuests(LogicalToday);
        OnQuestsChanged?.Invoke();
    }

    QuestDefinition FindInPool(string questID)
    {
        foreach (QuestDefinition def in questPool)
            if (def != null && def.ID == questID) return def;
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
