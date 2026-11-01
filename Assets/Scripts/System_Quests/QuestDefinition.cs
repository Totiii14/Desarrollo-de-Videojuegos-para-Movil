using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewQuest", menuName = "Misiones/Mision Diaria")]
public class QuestDefinition : ScriptableObject
{
    [Header("Identidad")]
    [SerializeField] private string questID;
    [SerializeField] private string title = "Nueva mision";
    [TextArea, SerializeField] private string description;
    [SerializeField] private Sprite icon;

    [Header("Objetivo")]
    [SerializeField] private QuestEventType eventType;
    [Tooltip("Opcional. Vacio = cuenta cualquiera. Ej: el MinigameID para 'jugar Memory Match', o el nombre de una comida.")]
    [SerializeField] private string filterKey;
    [Min(1), SerializeField] private int targetAmount = 1;

    [Header("Recompensas")]
    [SerializeField] private QuestReward[] rewards = { new QuestReward() };

    public string ID => string.IsNullOrEmpty(questID) ? name : questID;
    public string Title => title;
    public string Description => description;
    public Sprite Icon => icon;
    public QuestEventType EventType => eventType;
    public string FilterKey => filterKey;
    public int TargetAmount => Mathf.Max(1, targetAmount);
    public IReadOnlyList<QuestReward> Rewards => rewards;

    public string DescribeRewards(int multiplier = 1)
    {
        if (rewards == null) return "";

        var parts = new List<string>();
        foreach (QuestReward reward in rewards)
        {
            if (reward == null) continue;
            string text = reward.Describe(multiplier);
            if (!string.IsNullOrEmpty(text)) 
                parts.Add(text);
        }
        return string.Join(" + ", parts);
    }
}
