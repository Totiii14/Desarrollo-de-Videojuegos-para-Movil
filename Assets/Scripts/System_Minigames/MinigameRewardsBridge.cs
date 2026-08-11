using UnityEngine;

/// <summary>
/// Traduce el resultado de CUALQUIER minijuego en efectos sobre el bucle core
/// (consumo de energía, ganancia de afinidad de la criatura activa en Base).
/// Se suscribe al evento ESTÁTICO y genérico de MinigameManager, por lo que no
/// necesita conocer qué minijuego se jugó ni el manager necesita conocer a la
/// criatura: el acoplamiento es cero en ambas direcciones.
/// </summary>
public class MinigameRewardsBridge : MonoBehaviour
{
    [Header("Referencia a la criatura activa en Base")]
    [SerializeField] private Creature activeCreature;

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
        if (activeCreature == null)
        {
            Debug.LogWarning("[MinigameRewardsBridge] No hay criatura activa asignada, se ignora la recompensa.");
            return;
        }

        activeCreature.energy = Mathf.Clamp(activeCreature.energy - energyCostPerMinigame, 0f, 100f);

        float affinityGain = Mathf.Min(result.FinalScore * affinityPerScorePoint, maxAffinityGainPerMinigame);
        activeCreature.affinity = Mathf.Clamp(activeCreature.affinity + affinityGain, 0f, 100f);

        // Punto de extensión: acreditar monedas/experiencia vía un CurrencyManager o
        // ProgressionManager igualmente desacoplado, suscrito al mismo evento estático.
    }
}