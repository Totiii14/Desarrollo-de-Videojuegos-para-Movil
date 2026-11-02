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
    [SerializeField] private MinigameEndgameModalView endgameModal;

    [Header("Puntaje")]
    [SerializeField] private int pointsPerMeter = 1;
    [SerializeField] private int pointsPerCoin = 25;

    [Header("Condición de Éxito")]
    [SerializeField] private float minimumDistanceForSuccess = 10f;

    private string minigameID = "idle_runner";
    private int coinsCollected;
    private bool isRunning;

    private void Awake()
    {
        if (MinigameManager.Instance != null)
            MinigameManager.Instance.RegisterController(this);

        if (player != null)
        {
            player.OnObstacleHit += PauseForGameOver;
            player.OnCoinCollected += HandleCoinCollected;
        }

        if (hudView != null)
            hudView.BindQuitAction(AbandonMinigame);

        if (endgameModal == null)
            endgameModal = FindAnyObjectByType<MinigameEndgameModalView>(FindObjectsInactive.Include);

        if (endgameModal != null)
        {
            endgameModal.OnReviveConfirmed += ResumeFromRevive;
            endgameModal.OnModalFinalized += ConfirmGameOverAndExit;
        }
    }

    private void OnDestroy()
    {
        if (player != null)
        {
            player.OnObstacleHit -= PauseForGameOver;
            player.OnCoinCollected -= HandleCoinCollected;
        }

        if (endgameModal != null)
        {
            endgameModal.OnReviveConfirmed -= ResumeFromRevive;
            endgameModal.OnModalFinalized -= ConfirmGameOverAndExit;
        }
    }

    private void Start()
    {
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

        if (hudView != null) hudView.ResetHUD();
        if (endgameModal != null) endgameModal.ResetState();

        if (player != null)
        {
            player.SetupPuppet(data.VisualPuppetPrefab);
            player.ResetForNewRun();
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

    public void PauseForGameOver()
    {
        if (!isRunning) return;
        isRunning = false;

        if (difficulty != null) difficulty.StopTracking();
        if (generator != null) generator.StopGenerating();
        if (player != null) player.SetRunning(false);

        int finalScore = CalculateScore();
        if (endgameModal != null)
            endgameModal.Open(EndgameDisplayMode.Defeat, finalScore, coinsCollected);
        else
            ConfirmGameOverAndExit(coinsCollected);
    }

    public void ResumeFromRevive()
    {
        isRunning = true;
        if (difficulty != null) difficulty.BeginTracking();
        if (generator != null) generator.BeginGenerating();
        if (player != null)
        {
            player.ResetForNewRun();
            player.SetRunning(true);
        }
    }

    public void AbandonMinigame()
    {
        if (!isRunning) return;
        PauseForGameOver();
    }

    private void ConfirmGameOverAndExit(int finalCoins)
    {
        EndMinigame();
        float duration = difficulty != null ? difficulty.ElapsedSeconds : 0f;
        float distance = difficulty != null ? difficulty.DistanceTraveled : 0f;
        int finalScore = CalculateScore();
        bool wasSuccess = distance >= minimumDistanceForSuccess;

        MinigameResult result = new MinigameResult(minigameID, finalScore, finalCoins, duration, wasSuccess);
        OnMinigameCompleted?.Invoke(result);
    }

    private void Update()
    {
        if (!isRunning || hudView == null || difficulty == null) return;
        hudView.UpdateScore(CalculateScore(), animate: false);
        hudView.UpdateTimer(difficulty.ElapsedSeconds);
    }

    private void HandleCoinCollected(int amount)
    {
        if (!isRunning) return;
        coinsCollected += amount;
        if (hudView != null) hudView.UpdateCoins(coinsCollected);
    }

    private int CalculateScore()
    {
        int distanceScore = difficulty != null ? Mathf.FloorToInt(difficulty.DistanceTraveled * pointsPerMeter) : 0;
        int coinScore = coinsCollected * pointsPerCoin;
        return distanceScore + coinScore;
    }
}