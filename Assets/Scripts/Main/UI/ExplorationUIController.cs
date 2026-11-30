using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// La exploración: mandás a explorar y, cuando termina el tiempo, volvés con monedas.
// El tiempo es real (se guarda la hora de fin), así que sigue corriendo con la app cerrada.
public class ExplorationUIController : MonoBehaviour
{
    const string EndTimeKey = "ExplorationEndTime";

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

    // Al volver a la pantalla revisa si había una exploración en curso
    void OnEnable()
    {
        if (searchButton != null)
            LoadState();
    }

    // Muestra la cuenta regresiva y, cuando llega a cero, entrega la recompensa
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

    // Arranca una exploración y guarda a qué hora termina
    void OnSearch()
    {
        if (isExploring) return;

        endTime = DateTime.UtcNow.AddSeconds(ExplorationDurationSeconds);
        PlayerPrefs.SetString(EndTimeKey, endTime.Ticks.ToString());
        PlayerPrefs.Save();

        SetExploring(true);
    }

    // Lee si hay una exploración guardada en curso
    void LoadState()
    {
        string saved = PlayerPrefs.GetString(EndTimeKey, "");
        if (long.TryParse(saved, out long ticks))
        {
            endTime = new DateTime(ticks, DateTimeKind.Utc);
            SetExploring(true);
        }
        else
        {
            SetExploring(false);
        }
    }

    // Mientras explora, el botón queda deshabilitado
    void SetExploring(bool value)
    {
        isExploring = value;
        searchButton.interactable = !value;
    }

    // Termina la exploración: da las monedas y lo reporta para las misiones
    void FinishExploration()
    {
        PlayerPrefs.DeleteKey(EndTimeKey);
        PlayerPrefs.Save();
        SetExploring(false);

        economy.Add(SearchReward);
        QuestEvents.Report(QuestEventType.Explore);

        resultText.text = $"Exploration complete! +{SearchReward} coins";
    }

    // Click derecho en el Inspector para cortar la exploración actual (para probar)
    [ContextMenu("Reset Exploration")]
    public void ResetExploration()
    {
        PlayerPrefs.DeleteKey(EndTimeKey);
        PlayerPrefs.Save();
        if (searchButton != null) SetExploring(false);
        if (resultText != null) resultText.text = "";
    }

    // Formato hh:mm:ss, o mm:ss si falta menos de una hora
    string FormatTime(TimeSpan time)
    {
        return time.TotalHours >= 1
            ? $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes:00}:{time.Seconds:00}";
    }
}
