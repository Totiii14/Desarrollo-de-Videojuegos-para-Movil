using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ExplorationUIController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private CreatureCollectionManager collection;
    [SerializeField] private EconomyManager economy;
    [SerializeField] private Button searchButton;
    [SerializeField] private TMP_Text resultText;

    public int SearchReward = 10;

    void Start()
    {
        searchButton.onClick.AddListener(OnSearch);
    }

    void OnSearch()
    {
        PlayerProgressionManager progression = PlayerProgressionManager.Instance;
        int playerLevel = progression != null ? progression.Level : int.MaxValue;

        bool found = collection.TryUnlockNext(playerLevel);
        economy.Add(SearchReward);
        QuestEvents.Report(QuestEventType.Explore);

        if (found)
        {
            resultText.text = $"¡Encontraste una criatura nueva! (+{SearchReward} plata)";
            return;
        }

        int nextLevel = collection.GetNextRequiredLevel();
        resultText.text = nextLevel > 0
            ? $"Llegá a nivel {nextLevel} para encontrar nuevas criaturas. (+{SearchReward} plata)"
            : $"No hay más criaturas para encontrar por ahora. (+{SearchReward} plata)";
    }
}
