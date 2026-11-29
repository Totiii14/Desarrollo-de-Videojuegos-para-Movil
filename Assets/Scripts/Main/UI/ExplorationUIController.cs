using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ExplorationUIController : MonoBehaviour
{
    const string EndTimeKey = "ExplorationEndTime";

    [Header("References")]
    [SerializeField] private CreatureCollectionManager collection;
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
        if (searchButton != null)
            LoadState();
    }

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

    void OnSearch()
    {
        if (isExploring) return;

        endTime = DateTime.UtcNow.AddSeconds(ExplorationDurationSeconds);
        PlayerPrefs.SetString(EndTimeKey, endTime.Ticks.ToString());
        PlayerPrefs.Save();

        SetExploring(true);
    }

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

        PlayerProgressionManager progression = PlayerProgressionManager.Instance;
        int playerLevel = progression != null ? progression.Level : int.MaxValue;

        bool found = collection.TryUnlockNext(playerLevel);
        economy.Add(SearchReward);
        QuestEvents.Report(QuestEventType.Explore);

        if (found)
        {
            resultText.text = $"You found a new creature! (+{SearchReward} silver)";
            return;
        }

        int nextLevel = collection.GetNextRequiredLevel();
        resultText.text = nextLevel > 0
            ? $"Reach level {nextLevel} to find new creatures. (+{SearchReward} silver)"
            : $"No more creatures to find for now. (+{SearchReward} silver)";
    }

    [ContextMenu("Reset Exploration")]
    public void ResetExploration()
    {
        PlayerPrefs.DeleteKey(EndTimeKey);
        PlayerPrefs.Save();
        if (searchButton != null) SetExploring(false);
        if (resultText != null) resultText.text = "";
    }

    string FormatTime(TimeSpan time)
    {
        return time.TotalHours >= 1
            ? $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes:00}:{time.Seconds:00}";
    }
}
