using UnityEngine;

// Convierte el resultado de un minijuego en reportes para las misiones
public class MinigameQuestBridge : MonoBehaviour
{
    void OnEnable() => MinigameManager.OnAnyMinigameCompleted += HandleResult;
    void OnDisable() => MinigameManager.OnAnyMinigameCompleted -= HandleResult;

    void HandleResult(MinigameResult result)
    {
        QuestEvents.Report(QuestEventType.PlayMinigame, 1, result.MinigameID);

        if (result.WasSuccess)
            QuestEvents.Report(QuestEventType.WinMinigame, 1, result.MinigameID);

        if (result.CoinsCollected > 0)
            QuestEvents.Report(QuestEventType.CollectMinigameCoins, result.CoinsCollected, result.MinigameID);
    }
}
