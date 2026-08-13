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
            // Consumo de energía y ganancia de Afinidad
            activeCreature.energy = Mathf.Clamp(activeCreature.energy - energyCostPerMinigame, 0f, 100f);
            float affinityGain = Mathf.Min(result.FinalScore * affinityPerScorePoint, maxAffinityGainPerMinigame);
            activeCreature.affinity = Mathf.Clamp(activeCreature.affinity + affinityGain, 0f, 100f);
        }

        // Acreditación de Monedas en la Economía Global
        if (economyManager != null && result.CoinsCollected > 0)
        {
            economyManager.Add(result.CoinsCollected);
        }
    }
}