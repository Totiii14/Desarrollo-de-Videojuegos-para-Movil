using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MemoryMatchController : MonoBehaviour, IMinigameController
{
    public event Action<MinigameResult> OnMinigameCompleted;

    [Header("Arquitectura Local")]
    [SerializeField] private MinigameHUDView hudView;
    [SerializeField] private Transform boardParent;
    [SerializeField] private MemoryCardTapHandler cardPrefab;
    [SerializeField] private Sprite[] availableCardIcons;
    [SerializeField] private WorldGridOrthographicScaler gridScaler;
    [SerializeField] private MinigameEndgameModalView endgameModal;

    [Header("Layout del tablero")]
    [SerializeField] private Vector2 cardSpacing = new Vector2(1.2f, 1.5f);

    [Header("Dificultad progresiva")]
    [SerializeField] private int startingPairCount = 3;
    [SerializeField] private int pairIncreasePerStep = 1;
    [SerializeField] private int roundsPerDifficultyStep = 2;
    [SerializeField] private int maxPairCount = 8;

    [Header("Balance")]
    [SerializeField] private int pointsPerMatch = 50;
    [SerializeField] private int pointsPerCoin = 100;
    [SerializeField] private float mismatchDelaySeconds = 0.8f;
    [SerializeField] private float reviveTimeBonus = 15f;

    [Header("Tiempo límite")]
    [SerializeField] private float startingTimeSeconds = 40f;
    [SerializeField] private float bonusTimeSecondsPerRoundCleared = 12f;
    [SerializeField] private float timeDrainMultiplierIncreasePerStep = 0.15f;

    [Header("Audio")]
    [SerializeField] private AudioClip flipSound;

    private string minigameID = "memory_match";
    private readonly List<MemoryCardTapHandler> spawnedCards = new List<MemoryCardTapHandler>();
    private MemoryCardTapHandler firstFlipped;

    private int score;
    private int comboChain;
    private int roundNumber;
    private int currentPairCount;
    private int matchedPairsThisRound;
    private float timeRemaining;
    private float timeDrainMultiplier;
    private bool inputLocked;
    private bool isRunning;
    private float startTime;

    private void Awake()
    {
        if (MinigameManager.Instance != null)
            MinigameManager.Instance.RegisterController(this);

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
            Initialize(new MinigameInitData("memory_match_debug", 1f, null));
            StartMinigame();
        }
    }

    public void Initialize(MinigameInitData data)
    {
        minigameID = string.IsNullOrEmpty(data.MinigameID) ? "memory_match" : data.MinigameID;
        score = 0;
        comboChain = 0;
        roundNumber = 1;
        currentPairCount = Mathf.Min(startingPairCount, MaxPairsAvailable());
        timeRemaining = startingTimeSeconds;
        timeDrainMultiplier = 1f;

        if (hudView != null)
        {
            hudView.ResetHUD();
            hudView.UpdateTimer(timeRemaining);
        }

        if (endgameModal != null)
            endgameModal.ResetState();
    }

    public void StartMinigame()
    {
        isRunning = true;
        startTime = Time.time;
        StartRound();
    }

    public void EndMinigame()
    {
        isRunning = false;
        ClearBoard();
    }

    public void PauseForGameOver()
    {
        isRunning = false;
        inputLocked = true;

        int coins = CalculateCoinsSoFar();
        if (endgameModal != null)
            endgameModal.Open(EndgameDisplayMode.Defeat, score, coins);
        else
            ConfirmGameOverAndExit(coins);
    }

    public void ResumeFromRevive()
    {
        timeRemaining += reviveTimeBonus;
        if (hudView != null) hudView.UpdateTimer(timeRemaining);
        inputLocked = false;
        isRunning = true;
    }

    public void AbandonMinigame()
    {
        if (!isRunning) return;
        PauseForGameOver();
    }

    private void ConfirmGameOverAndExit(int finalCoins)
    {
        EndMinigame();
        float duration = Time.time - startTime;
        MinigameResult result = new MinigameResult(minigameID, score, finalCoins, duration, score > 0);
        OnMinigameCompleted?.Invoke(result);
    }

    private void Update()
    {
        if (!isRunning) return;

        timeRemaining -= Time.deltaTime * timeDrainMultiplier;

        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            if (hudView != null) hudView.UpdateTimer(timeRemaining);
            PauseForGameOver();
            return;
        }

        if (hudView != null) hudView.UpdateTimer(timeRemaining);
    }

    private int MaxPairsAvailable() => Mathf.Min(maxPairCount, availableCardIcons.Length);

    private void StartRound()
    {
        ClearBoard();
        matchedPairsThisRound = 0;
        firstFlipped = null;
        inputLocked = false;

        List<Sprite> deck = BuildShuffledDeck(currentPairCount);
        foreach (Sprite icon in deck)
        {
            MemoryCardTapHandler card = Instantiate(cardPrefab, boardParent);
            card.Setup(icon);
            card.OnCardTapped += HandleCardTapped;
            spawnedCards.Add(card);
        }

        LayoutCards();

        if (gridScaler != null) gridScaler.FitGridToScreen();
    }

    private void LayoutCards()
    {
        int total = spawnedCards.Count;
        if (total == 0 || boardParent == null) return;

        int columns = Mathf.CeilToInt(Mathf.Sqrt(total));
        int rows = Mathf.CeilToInt((float)total / columns);

        float startX = -(columns - 1) * cardSpacing.x * 0.5f;
        float startY = (rows - 1) * cardSpacing.y * 0.5f;

        for (int i = 0; i < total; i++)
        {
            int col = i % columns;
            int row = i / columns;
            Vector3 localOffset = new Vector3(startX + col * cardSpacing.x, startY - row * cardSpacing.y, 0f);
            spawnedCards[i].transform.position = boardParent.position + localOffset;
        }
    }

    private List<Sprite> BuildShuffledDeck(int pairCount)
    {
        List<Sprite> pool = new List<Sprite>(availableCardIcons);
        Shuffle(pool);

        List<Sprite> deck = new List<Sprite>(pairCount * 2);
        for (int i = 0; i < pairCount; i++)
        {
            deck.Add(pool[i]);
            deck.Add(pool[i]);
        }

        Shuffle(deck);
        return deck;
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    private void HandleCardTapped(MemoryCardTapHandler card)
    {
        if (!isRunning || inputLocked || card.IsFaceUp || card.IsMatched) return;

        AudioManager.Play(flipSound);
        card.SetFaceUp(true);

        if (firstFlipped == null)
        {
            firstFlipped = card;
            return;
        }

        inputLocked = true;
        StartCoroutine(ResolvePairRoutine(firstFlipped, card));
        firstFlipped = null;
    }

    private IEnumerator ResolvePairRoutine(MemoryCardTapHandler first, MemoryCardTapHandler second)
    {
        bool isMatch = first.Icon == second.Icon;

        if (isMatch)
        {
            yield return new WaitForSeconds(0.2f);

            first.SetMatched();
            second.SetMatched();

            comboChain++;
            score += pointsPerMatch * comboChain;
            matchedPairsThisRound++;

            if (hudView != null)
            {
                hudView.UpdateScore(score);
                hudView.ShowCombo(comboChain);
                hudView.UpdateCoins(CalculateCoinsSoFar());
            }

            if (matchedPairsThisRound >= currentPairCount)
            {
                yield return new WaitForSeconds(0.5f);
                AdvanceRound();
            }
        }
        else
        {
            comboChain = 0;
            if (hudView != null) hudView.ShowCombo(0);

            first.ShakeMismatch();
            second.ShakeMismatch();

            yield return new WaitForSeconds(mismatchDelaySeconds);

            first.SetFaceUp(false);
            second.SetFaceUp(false);
        }

        inputLocked = false;
    }

    private void AdvanceRound()
    {
        roundNumber++;
        timeRemaining += bonusTimeSecondsPerRoundCleared;
        if (hudView != null) hudView.UpdateTimer(timeRemaining);

        if (roundNumber % roundsPerDifficultyStep == 0)
        {
            currentPairCount = Mathf.Min(currentPairCount + pairIncreasePerStep, MaxPairsAvailable());
            timeDrainMultiplier += timeDrainMultiplierIncreasePerStep;
        }

        StartRound();
    }

    private int CalculateCoinsSoFar() => pointsPerCoin > 0 ? score / pointsPerCoin : 0;

    private void ClearBoard()
    {
        for (int i = 0; i < spawnedCards.Count; i++)
        {
            if (spawnedCards[i] != null)
                Destroy(spawnedCards[i].gameObject);
        }
        spawnedCards.Clear();
    }
}