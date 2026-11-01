using UnityEngine;

public class MinigameRewardsBridge : MonoBehaviour
{
    [Header("Referencias a la Base")]
    [SerializeField] private Creature activeCreature;
    [SerializeField] private EconomyManager economyManager; // NUEVO

    [Header("Balance de recompensas")]
    [SerializeField] private float energyCostPerMinigame = 15f;
    [SerializeField] private float affinityPerScorePoint = 0.5f;
    [SerializeField] private float maxAffinityGainPerMinigame = 20f;

    [Header("Experiencia de la mascota")]
    [SerializeField] private float baseXpPerMinigame = 5f;
    [SerializeField] private float xpPerScorePoint = 0.25f;
    [SerializeField] private float maxXpPerMinigame = 25f;
    [SerializeField] private float winXpBonus = 5f;

    void OnEnable()
    {
        MinigameManager.OnAnyMinigameCompleted += HandleResult;
    }

    void OnDisable()
    {
        MinigameManager.OnAnyMinigameCompleted -= HandleResult;
    }

    void HandleResult(MinigameResult result)
    {
        if (activeCreature != null)
        {
            // Consumo de energía, ganancia de afinidad y experiencia de la mascota
            float affinityGain = Mathf.Min(result.FinalScore * affinityPerScorePoint, maxAffinityGainPerMinigame);
            float xpGain = Mathf.Min(baseXpPerMinigame + result.FinalScore * xpPerScorePoint, maxXpPerMinigame);
            if (result.WasSuccess) xpGain += winXpBonus;

            activeCreature.RewardFromMinigame(energyCostPerMinigame, affinityGain, xpGain);
        }

        // Acreditación de Monedas en la Economía Global
        if (economyManager != null && result.CoinsCollected > 0)
        {
            economyManager.Add(result.CoinsCollected);
        }
    }
}
