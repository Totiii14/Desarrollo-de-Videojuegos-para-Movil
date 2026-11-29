using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class EndlessRunnerController : MonoBehaviour, IMinigameController
{
    public event Action<MinigameResult> OnMinigameCompleted;

    [Header("Arquitectura Local")]
    [SerializeField] private EndlessRunnerPlayer player;
    [SerializeField] private EndlessLevelGenerator generator;
    [SerializeField] private EndlessDifficulty difficulty;
    [SerializeField] private MinigameHUDView hudView;
    [SerializeField] private MinigameEndgameModalView endgameModal;

    [Header("Inicio")]
    [SerializeField] private GameObject tapToStartPrompt;

    [Header("Puntaje")]
    [SerializeField] private int pointsPerMeter = 1;
    [SerializeField] private int pointsPerCoin = 25;

    [Header("Condición de Éxito")]
    [SerializeField] private float minimumDistanceForSuccess = 10f;

    private string minigameID = "idle_runner";
    private int coinsCollected;
    private bool isRunning;
    private bool isWaitingToStart;
    private int waitingSinceFrame;
    private readonly List<RaycastResult> raycastResults = new List<RaycastResult>();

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
        coinsCollected = 0;

        if (difficulty != null) difficulty.ResetTracking();
        WaitForTap();
    }

    public void EndMinigame()
    {
        StopRun();
    }

    public void PauseForGameOver()
    {
        if (!isRunning) return;
        ShowGameOver();
    }

    public void ResumeFromRevive()
    {
        if (player != null) player.ResetForNewRun();
        WaitForTap();
    }

    public void AbandonMinigame()
    {
        if (!isRunning && !isWaitingToStart) return;
        ShowGameOver();
    }

    private void WaitForTap()
    {
        isRunning = false;
        isWaitingToStart = true;
        waitingSinceFrame = Time.frameCount;

        if (generator != null) generator.PrepareLevel();
        if (player != null) player.Idle();
        if (tapToStartPrompt != null) tapToStartPrompt.SetActive(true);
    }

    private void BeginRun()
    {
        isWaitingToStart = false;
        isRunning = true;

        if (tapToStartPrompt != null) tapToStartPrompt.SetActive(false);
        if (difficulty != null) difficulty.ResumeTracking();
        if (generator != null) generator.StartMoving();
        if (player != null) player.SetRunning(true);
    }

    private void StopRun()
    {
        isRunning = false;
        isWaitingToStart = false;

        if (tapToStartPrompt != null) tapToStartPrompt.SetActive(false);
        if (difficulty != null) difficulty.StopTracking();
        if (generator != null) generator.StopGenerating();
        if (player != null) player.SetRunning(false);
    }

    private void ShowGameOver()
    {
        StopRun();

        int finalScore = CalculateScore();
        if (endgameModal != null)
            endgameModal.Open(EndgameDisplayMode.Defeat, finalScore, coinsCollected);
        else
            ConfirmGameOverAndExit(coinsCollected);
    }

    private bool WasStartPressed()
    {
        if (Time.frameCount <= waitingSinceFrame) return false;
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) return true;
        if (Pointer.current == null || !Pointer.current.press.wasPressedThisFrame) return false;

        return !IsOverButton(Pointer.current.position.ReadValue());
    }

    private bool IsOverButton(Vector2 screenPosition)
    {
        if (EventSystem.current == null) return false;

        PointerEventData pointer = new PointerEventData(EventSystem.current) { position = screenPosition };
        raycastResults.Clear();
        EventSystem.current.RaycastAll(pointer, raycastResults);

        for (int i = 0; i < raycastResults.Count; i++)
        {
            if (raycastResults[i].gameObject.GetComponentInParent<Selectable>() != null) return true;
        }

        return false;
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
        if (isWaitingToStart)
        {
            if (WasStartPressed()) BeginRun();
            return;
        }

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