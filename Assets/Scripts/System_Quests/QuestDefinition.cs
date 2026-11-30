using System.Collections.Generic;
using UnityEngine;

// Una misión diaria: qué acción cuenta, cuántas veces y qué da
[CreateAssetMenu(fileName = "NewQuest", menuName = "Misiones/Mision Diaria")]
public class QuestDefinition : ScriptableObject
{
    [Header("Identidad")]
    [SerializeField] private string questID;
    [SerializeField] private string title = "New quest";
    [TextArea, SerializeField] private string description;

    [Header("Objetivo")]
    [SerializeField] private QuestEventType eventType;
    [Tooltip("Opcional. Vacío = cuenta cualquiera. Ej: el MinigameID o el nombre de una comida")]
    [SerializeField] private string filterKey;
    [Min(1), SerializeField] private int targetAmount = 1;

    [Header("Recompensas")]
    [SerializeField] private QuestReward[] rewards = { new QuestReward() };

    public string ID => string.IsNullOrEmpty(questID) ? name : questID;
    public string Title => title;
    public string Description => description;
    public QuestEventType EventType => eventType;
    public string FilterKey => filterKey;
    public int TargetAmount => targetAmount;
    public IReadOnlyList<QuestReward> Rewards => rewards;

    // Ej: "20 coins + 2x Meat"
    public string DescribeRewards()
    {
        var parts = new List<string>();
        foreach (QuestReward reward in rewards)
        {
            string text = reward.Describe();
            if (!string.IsNullOrEmpty(text)) parts.Add(text);
        }
        return string.Join(" + ", parts);
    }
}
