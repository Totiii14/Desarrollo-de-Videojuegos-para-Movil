using System;
using UnityEngine;

public class EndlessRunnerController : MonoBehaviour, IMinigameController
{
    public event Action<MinigameResult> OnMinigameCompleted;

    [Header("Arquitectura Local")]
    [SerializeField] private EndlessRunnerPlayer player;
    [SerializeField] private EndlessLevelGenerator generator;
    [SerializeField] private EndlessDifficulty difficulty;
    [SerializeField] private MinigameHUDView hudView;

    [Header("Puntaje")]
    [Tooltip("Puntos otorgados por cada unidad de distancia recorrida.")]
    [SerializeField] private int pointsPerMeter = 1;
    [Tooltip("Puntos otorgados por cada moneda recolectada.")]
    [SerializeField] private int pointsPerCoin = 25;

    [Header("Condición de Éxito")]
    [Tooltip("Distancia mínima recorrida para que la partida cuente como WasSuccess = true en el MinigameResult.")]
    [SerializeField] private float minimumDistanceForSuccess = 10f;

    string minigameID = "idle_runner";
    int coinsCollected;
    bool isRunning;

    void Awake()
    {
        if (MinigameManager.Instance != null)
            MinigameManager.Instance.RegisterController(this);

        if (player != null)
        {
            player.OnObstacleHit += HandlePlayerDied;
            player.OnCoinCollected += HandleCoinCollected;
        }

        if (hudView != null)
            hudView.BindQuitAction(AbandonMinigame);
    }

    void Start()
    {
        // Debug harness para pruebas aisladas en el Editor, mismo patrón que los demás minijuegos.
        if (MinigameManager.Instance == null)
        {
            Initialize(new MinigameInitData("idle_runner_debug", 1f, null));
            StartMinigame();
        }
    }

    public void Initialize(MinigameInitData data)
    {
        minigameID = string.IsNullOrEmpty(data.MinigameID) ? "idle_runner" : data.MinigameID;
        coinsCollected = 0;

        if (hudView != null)
            hudView.ResetHUD();

        if (player != null)
        {
            player.ResetForNewRun();
            player.SetupPuppet(data.VisualPuppetPrefab);
        }
    }

    public void StartMinigame()
    {
        isRunning = true;
        coinsCollected = 0;

        if (difficulty != null) difficulty.BeginTracking();
        if (generator != null) generator.BeginGenerating();
        if (player != null) player.SetRunning(true);
    }

    public void EndMinigame()
    {
        isRunning = false;

        if (difficulty != null) difficulty.StopTracking();
        if (generator != null) generator.StopGenerating();
        if (player != null) player.SetRunning(false);
    }

    public void AbandonMinigame()
    {
        if (!isRunning) return;
        FinishGame();
    }

    void Update()
    {
        if (!isRunning || hudView == null || difficulty == null) return;

        // Refresco continuo: en un endless runner el puntaje crece todo el tiempo con la distancia.
        hudView.UpdateScore(CalculateScore(), animate: false);
        hudView.UpdateTimer(difficulty.ElapsedSeconds); // Reutilizado como "tiempo transcurrido", no como cuenta regresiva.
    }

    void HandleCoinCollected(int amount)
    {
        if (!isRunning) return;

        coinsCollected += amount;
        if (hudView != null) hudView.UpdateCoins(coinsCollected);
    }

    void HandlePlayerDied()
    {
        if (!isRunning) return;
        FinishGame();
    }

    int CalculateScore()
    {
        int distanceScore = difficulty != null ? Mathf.FloorToInt(difficulty.DistanceTraveled * pointsPerMeter) : 0;
        int coinScore = coinsCollected * pointsPerCoin;
        return distanceScore + coinScore;
    }

    void FinishGame()
    {
        isRunning = false;

        float duration = difficulty != null ? difficulty.ElapsedSeconds : 0f;
        float distance = difficulty != null ? difficulty.DistanceTraveled : 0f;
        int finalScore = CalculateScore();
        bool wasSuccess = distance >= minimumDistanceForSuccess;

        Debug.Log($"[EndlessRunner] Game Over -> Score: {finalScore} | Distancia: {distance:F1}m | " +
                  $"Monedas: {coinsCollected} | Duración: {duration:F1}s | Éxito: {wasSuccess}");

        MinigameResult result = new MinigameResult(minigameID, finalScore, coinsCollected, duration, wasSuccess);
        OnMinigameCompleted?.Invoke(result);
    }
}
