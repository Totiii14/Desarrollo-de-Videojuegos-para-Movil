using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SimonSaysController : MonoBehaviour, IMinigameController
{
    public event Action<MinigameResult> OnMinigameCompleted;

    [Header("Arquitectura Local")]
    [SerializeField] private MinigameHUDView hudView;
    [SerializeField] private SimonButtonHandler[] buttons;
    [SerializeField] private WorldGridOrthographicScaler gridScaler;

    [Header("Ritmo de la secuencia")]
    [SerializeField] private float showStepInterval = 0.6f;
    [SerializeField] private float delayBeforeFirstShow = 0.8f;
    [SerializeField] private float delayBeforeNextRound = 1f;

    [Header("Balance de Recompensas")]
    [SerializeField] private int pointsPerRound = 100;
    [SerializeField] private int pointsPerCoin = 100;

    [Header("Audio")]
    [SerializeField] private AudioClip buttonSound;

    private string minigameID = "simon_says";
    private readonly List<int> sequence = new List<int>();
    private int playerProgress;
    private int roundNumber;
    private int score;
    private bool isRunning;
    private bool inputLocked;
    private float startTime;

    void Awake()
    {
        if (MinigameManager.Instance != null)
            MinigameManager.Instance.RegisterController(this);

        if (hudView != null)
            hudView.BindQuitAction(AbandonMinigame);

        for (int i = 0; i < buttons.Length; i++)
            buttons[i].OnButtonTapped += HandleButtonTapped;
    }

    void Start()
    {
        if (MinigameManager.Instance == null)
        {
            Initialize(new MinigameInitData("simon_says_debug", 1f, null));
            StartMinigame();
        }
    }

    public void Initialize(MinigameInitData data)
    {
        minigameID = string.IsNullOrEmpty(data.MinigameID) ? "simon_says" : data.MinigameID;
        sequence.Clear();
        playerProgress = 0;
        roundNumber = 0;
        score = 0;

        if (hudView != null) hudView.ResetHUD();

        if (gridScaler != null)
        {
            gridScaler.FitGridToScreen();
        }
    }

    public void StartMinigame()
    {
        isRunning = true;
        startTime = Time.time;
        SetButtonsInteractable(false);
        StartCoroutine(NextRoundRoutine());
    }

    public void EndMinigame()
    {
        isRunning = false;
        StopAllCoroutines();
        SetButtonsInteractable(false);
    }

    public void AbandonMinigame()
    {
        if (!isRunning) return;
        FinishGame();
    }

    IEnumerator NextRoundRoutine()
    {
        roundNumber++;
        sequence.Add(UnityEngine.Random.Range(0, buttons.Length));
        playerProgress = 0;
        inputLocked = true;
        SetButtonsInteractable(false);

        yield return new WaitForSeconds(delayBeforeFirstShow);

        for (int i = 0; i < sequence.Count; i++)
        {
            buttons[sequence[i]].PlayLitFeedback();
            AudioManager.Play(buttonSound);
            yield return new WaitForSeconds(showStepInterval);
        }

        inputLocked = false;
        SetButtonsInteractable(true);
    }

    void HandleButtonTapped(SimonButtonHandler button)
    {
        if (!isRunning || inputLocked) return;

        AudioManager.Play(buttonSound);

        int expected = sequence[playerProgress];

        if (button.ButtonIndex == expected)
        {
            button.PlayLitFeedback();
            playerProgress++;

            if (playerProgress >= sequence.Count)
            {
                inputLocked = true;
                SetButtonsInteractable(false);

                score += pointsPerRound * roundNumber;
                if (hudView != null)
                {
                    hudView.UpdateScore(score);
                    hudView.ShowCombo(roundNumber);
                    hudView.UpdateCoins(CalculateCoinsSoFar());
                }

                StartCoroutine(AdvanceAfterDelay());
            }
        }
        else
        {
            inputLocked = true;
            SetButtonsInteractable(false);
            button.PlayWrongFeedback();
            FinishGame();
        }
    }

    IEnumerator AdvanceAfterDelay()
    {
        yield return new WaitForSeconds(delayBeforeNextRound);
        StartCoroutine(NextRoundRoutine());
    }

    void SetButtonsInteractable(bool value)
    {
        for (int i = 0; i < buttons.Length; i++)
            buttons[i].SetInteractable(value);
    }

    int CalculateCoinsSoFar() => pointsPerCoin > 0 ? score / pointsPerCoin : 0;

    void FinishGame()
    {
        isRunning = false;
        StopAllCoroutines();

        float duration = Time.time - startTime;
        int coinsEarned = CalculateCoinsSoFar();

        Debug.Log($"[SimonSays] Partida finalizada. Score: {score} | Ronda alcanzada: {roundNumber} | Monedas: {coinsEarned} | Duración: {duration:F1}s");

        MinigameResult result = new MinigameResult(minigameID, score, coinsEarned, duration, score > 0);
        OnMinigameCompleted?.Invoke(result);
    }
}