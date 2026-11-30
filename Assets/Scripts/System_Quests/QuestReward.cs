using System;

public enum QuestRewardType
{
    Coins,
    Food
}

[Serializable]
public class QuestReward
{
    public QuestRewardType type = QuestRewardType.Coins;
    public int amount = 10;
    public FoodType food;

    public string Describe()
    {
        switch (type)
        {
            case QuestRewardType.Coins: return $"{amount} coins";
            case QuestRewardType.Food: return food != null ? $"{amount}x {food.foodName}" : "";
            default: return "";
        }
    }
}
