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

    public string Describe(int multiplier = 1)
    {
        int total = amount * multiplier;
        switch (type)
        {
            case QuestRewardType.Coins: return $"{total} monedas";
            case QuestRewardType.Food: return food != null ? $"{total}x {food.foodName}" : "";
            default: return "";
        }
    }
}
