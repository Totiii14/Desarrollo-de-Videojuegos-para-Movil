using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Exploración con tiempo real: al terminar da monedas (sigue corriendo con la app cerrada)
public class ExplorationUIController : MonoBehaviour
{
    public const string EndTimeKey = "ExplorationEndTime";

    [Header("References")]
    [SerializeField] private EconomyManager economy;
    [SerializeField] private Button searchButton;
    [SerializeField] private TMP_Text resultText;

    public int SearchReward = 10;
    public float ExplorationDurationSeconds = 3600f;

    bool isExploring;
    DateTime endTime;

    void Start()
    {
        searchButton.onClick.AddListener(OnSearch);
        LoadState();
    }

    void OnEnable()
    {
        if (searchButton != null) LoadState();
    }

    // Cuenta regresiva; al llegar a cero entrega la recompensa
    void Update()
    {
        if (!isExploring) return;

        TimeSpan remaining = endTime - DateTime.UtcNow;
        if (remaining <= TimeSpan.Zero)
        {
            FinishExploration();
            return;
        }

        resultText.text = $"Exploring... {FormatTime(remaining)}";
    }

    // Guarda a qué hora termina la exploración
    void OnSearch()
    {
        if (isExploring) return;

        endTime = DateTime.UtcNow.AddSeconds(ExplorationDurationSeconds);
        PlayerPrefs.SetString(EndTimeKey, endTime.Ticks.ToString());
        PlayerPrefs.Save();
        SetExploring(true);
    }

    // Retoma una exploración guardada, si hay
    void LoadState()
    {
        bool hasSaved = long.TryParse(PlayerPrefs.GetString(EndTimeKey, ""), out long ticks);
        if (hasSaved) endTime = new DateTime(ticks, DateTimeKind.Utc);
        SetExploring(hasSaved);
    }

    void SetExploring(bool value)
    {
        isExploring = value;
        searchButton.interactable = !value;
    }

    void FinishExploration()
    {
        PlayerPrefs.DeleteKey(EndTimeKey);
        PlayerPrefs.Save();
        SetExploring(false);

        economy.Add(SearchReward);
        QuestEvents.Report(QuestEventType.Explore);
        resultText.text = $"Exploration complete! +{SearchReward} coins";
    }

    // Click derecho en el Inspector para cortar la exploración (para probar)
    [ContextMenu("Reset Exploration")]
    public void ResetExploration()
    {
        PlayerPrefs.DeleteKey(EndTimeKey);
        PlayerPrefs.Save();
        if (searchButton != null) SetExploring(false);
        if (resultText != null) resultText.text = "";
    }

    // hh:mm:ss, o mm:ss si falta menos de una hora
    string FormatTime(TimeSpan time)
    {
        return time.TotalHours >= 1
            ? $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes:00}:{time.Seconds:00}";
    }
}
