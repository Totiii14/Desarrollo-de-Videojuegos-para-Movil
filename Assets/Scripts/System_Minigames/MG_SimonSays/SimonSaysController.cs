using DG.Tweening;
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
    [SerializeField] private MinigameEndgameModalView endgameModal;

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

        // Búsqueda defensiva si olvidaste arrastrarlo en el Inspector
        if (endgameModal == null)
            endgameModal = FindAnyObjectByType<MinigameEndgameModalView>(FindObjectsInactive.Include);

        if (endgameModal != null)
        {
            endgameModal.OnReviveConfirmed += ResumeFromRevive;
            endgameModal.OnModalFinalized += ConfirmGameOverAndExit;
        }
        else
        {
            Debug.LogError("[SimonSaysController] ¡Falta MinigameEndgameModalView en la escena!");
        }
    }



    private void OnDestroy()
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] != null)
                buttons[i].OnButtonTapped -= HandleButtonTapped;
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
        if (endgameModal != null) endgameModal.ResetState();
        if (gridScaler != null) gridScaler.FitGridToScreen();
    }

    public void StartMinigame()
    {
        isRunning = true;
        startTime = Time.time;
        SetButtonsInteractable(false);
        StartCoroutine(NextRoundRoutine(isNewStep: true));
    }

    public void EndMinigame()
    {
        isRunning = false;
        StopAllCoroutines();
        SetButtonsInteractable(false);
    }

    public void PauseForGameOver()
    {
        isRunning = false;
        StopAllCoroutines();
        SetButtonsInteractable(false);

        // Limpiar animaciones de sacudida o glow activas en los botones
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] != null)
                buttons[i].transform.DOKill();
        }

        int coins = CalculateCoinsSoFar();
        Debug.Log($"[SimonSaysController] Derrota detectada. Monedas calculadas: {coins}. Abriendo modal...");

        if (endgameModal != null)
        {
            endgameModal.Open(EndgameDisplayMode.Defeat, score, coins);
        }
        else
        {
            Debug.LogWarning("[SimonSaysController] No hay endgameModal vinculado. Saliendo directamente.");
            ConfirmGameOverAndExit(coins);
        }
    }



    public void ResumeFromRevive()
    {
        isRunning = true;
        playerProgress = 0;
        StartCoroutine(NextRoundRoutine(isNewStep: false));
    }

    public void AbandonMinigame()
    {
        if (!isRunning) return;

        EndMinigame();

        if (endgameModal != null)
            endgameModal.ResetState();

        ConfirmGameOverAndExit(CalculateCoinsSoFar());
    }



    private void ConfirmGameOverAndExit(int finalCoins)
    {
        Debug.Log("[SimonSaysController] ConfirmGameOverAndExit invocado. Notificando a MinigameManager...");
        EndMinigame();
        float duration = Time.time - startTime;
        MinigameResult result = new MinigameResult(minigameID, score, finalCoins, duration, score > 0);

        if (OnMinigameCompleted != null)
        {
            OnMinigameCompleted.Invoke(result);
        }
        else
        {
            Debug.LogError("[SimonSaysController] ¡ERROR CRÍTICO! Nadie está suscrito a OnMinigameCompleted. MinigameManager no está escuchando.");
        }
    }


    private IEnumerator NextRoundRoutine(bool isNewStep)
    {
        if (isNewStep)
        {
            roundNumber++;
            sequence.Add(UnityEngine.Random.Range(0, buttons.Length));
        }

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

    private void HandleButtonTapped(SimonButtonHandler button)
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
            PauseForGameOver();
        }
    }

    private IEnumerator AdvanceAfterDelay()
    {
        yield return new WaitForSeconds(delayBeforeNextRound);
        StartCoroutine(NextRoundRoutine(isNewStep: true));
    }

    private void SetButtonsInteractable(bool value)
    {
        for (int i = 0; i < buttons.Length; i++)
            buttons[i].SetInteractable(value);
    }

    private int CalculateCoinsSoFar() => pointsPerCoin > 0 ? score / pointsPerCoin : 0;
}