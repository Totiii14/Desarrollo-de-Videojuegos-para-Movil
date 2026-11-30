using System;
using UnityEngine;

// El nivel del jugador (distinto del nivel de cada mascota).
// Sube al dar de comer, jugar con la mascota y reclamar misiones diarias,
// y desbloquea comidas y cosméticos en la tienda y nuevas mascotas en la exploración.
public class PlayerProgressionManager : MonoBehaviour
{
    static PlayerProgressionManager instance;

    // Si alguien lo pide antes de su Awake, lo busca en la escena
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

    // Solo acciones que cuestan algo (comida o energía), para que no se pueda farmear tocando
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

    // Cambió la XP o el nivel
    public event Action OnProgressChanged;
    // Subió de nivel (manda el nivel nuevo)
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

    // Escucha las acciones del jugador y los reclamos de misiones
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

    // De todas las acciones reportadas, solo comer y jugar dan XP de jugador
    void HandleQuestEvent(QuestEventType type, string key, int amount)
    {
        if (type == QuestEventType.FeedCreature) AddXp(xpPerFeed * amount);
        else if (type == QuestEventType.PlayWithCreature) AddXp(xpPerPlay * amount);
    }

    void HandleQuestClaimed() => AddXp(xpPerQuestClaimed);

    // ¿El jugador ya llegó al nivel que pide algo? (lo usan las tiendas)
    public bool IsUnlocked(int requiredLevel) => level >= requiredLevel;

    // Restaura el nivel y la XP desde el archivo de guardado
    public void SetProgress(int savedLevel, int savedXp)
    {
        level = Mathf.Max(1, savedLevel);
        xp = Mathf.Clamp(savedXp, 0, XpToNextLevel - 1);
        OnProgressChanged?.Invoke();
    }

    // Suma XP y sube de nivel las veces que haga falta
    void AddXp(int amount)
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
}
