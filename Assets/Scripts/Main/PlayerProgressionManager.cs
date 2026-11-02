using System;
using UnityEngine;

/// <summary>
/// Nivel general de la cuenta, independiente del nivel de cada mascota.
/// Sube con las actividades de cuidado y al reclamar misiones diarias, y desbloquea
/// objetos de la tienda y nuevas criaturas en la exploración.
/// </summary>
public class PlayerProgressionManager : MonoBehaviour
{
    static PlayerProgressionManager instance;

    public static PlayerProgressionManager Instance
    {
        get
        {
            if (instance == null) instance = FindAnyObjectByType<PlayerProgressionManager>();
            return instance;
        }
    }

    [Header("Curva de experiencia")]
    [Tooltip("XP necesaria para pasar de nivel N a N+1 = N * este valor.")]
    [Min(1), SerializeField] private int xpPerLevelBase = 100;

    // Solo acciones con coste (comida / energía) para que no se pueda farmear tocando
    [Header("XP por actividades de cuidado")]
    [SerializeField] private int xpPerFeed = 4;
    [SerializeField] private int xpPerPlay = 4;

    [Header("XP por misiones diarias")]
    [SerializeField] private DailyQuestManager dailyQuests;
    [SerializeField] private int xpPerQuestClaimed = 25;

    [Header("Sonidos")]
    [SerializeField] private AudioClip levelUpSound;

    int level = 1;
    int xp;

    public event Action OnProgressChanged;
    public event Action<int> OnLevelUp;

    public int Level => level;
    public int Xp => xp;
    public int XpToNextLevel => level * xpPerLevelBase;

    void Awake()
    {
        if (instance == null) instance = this;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void OnEnable()
    {
        QuestEvents.OnReported += HandleQuestEvent;
        if (dailyQuests == null) dailyQuests = FindAnyObjectByType<DailyQuestManager>();
        if (dailyQuests != null) dailyQuests.OnQuestClaimed += HandleQuestClaimed;
    }

    void OnDisable()
    {
        QuestEvents.OnReported -= HandleQuestEvent;
        if (dailyQuests != null) dailyQuests.OnQuestClaimed -= HandleQuestClaimed;
    }

    void HandleQuestEvent(QuestEventType type, string key, int amount)
    {
        switch (type)
        {
            case QuestEventType.FeedCreature: AddXp(xpPerFeed * amount); break;
            case QuestEventType.PlayWithCreature: AddXp(xpPerPlay * amount); break;
        }
    }

    void HandleQuestClaimed() => AddXp(xpPerQuestClaimed);

    public bool IsUnlocked(int requiredLevel) => level >= requiredLevel;

    public void AddXp(int amount)
    {
        if (amount <= 0) return;

        xp += amount;
        while (xp >= XpToNextLevel)
        {
            xp -= XpToNextLevel;
            level++;
            AudioManager.Play(levelUpSound, overlap: false);
            OnLevelUp?.Invoke(level);
        }
        OnProgressChanged?.Invoke();
    }

    public void SetProgress(int savedLevel, int savedXp)
    {
        level = Mathf.Max(1, savedLevel);
        xp = Mathf.Clamp(savedXp, 0, XpToNextLevel - 1);
        OnProgressChanged?.Invoke();
    }
}
