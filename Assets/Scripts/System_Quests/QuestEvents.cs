using System;

public enum QuestEventType
{
    FeedCreature,
    PetCreature,
    PlayWithCreature,
    SleepCreature,
    Explore,
    SpendCoins,
    LevelUp,
    PlayMinigame,
    WinMinigame,
    CollectMinigameCoins,
    WatchAd
}

public static class QuestEvents
{
    public static event Action<QuestEventType, string, int> OnReported;

    public static void Report(QuestEventType type, int amount = 1, string key = "")
    {
        if (amount <= 0) return;
        OnReported?.Invoke(type, key ?? "", amount);
    }
}
