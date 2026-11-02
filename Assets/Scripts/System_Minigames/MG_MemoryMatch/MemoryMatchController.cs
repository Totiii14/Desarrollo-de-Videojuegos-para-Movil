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

    [Header("Layout del tablero")]
    [SerializeField] private Vector2 cardSpacing = new Vector2(1.2f, 1.5f);

    [Header("Dificultad progresiva")]
    [SerializeField] private int startingPairCount = 3;
    [SerializeField] private int pairIncreasePerStep = 1;
    [SerializeField] private int roundsPerDifficultyStep = 2;
    [SerializeField] private int maxPairCount = 8;

    [Header("Balance de Recompensas")]
    [SerializeField] private int pointsPerMatch = 50;
    [SerializeField] private int pointsPerCoin = 100;
    [SerializeField] private float mismatchDelaySeconds = 0.8f;

    [Header("Tiempo límite")]
    [SerializeField] private float startingTimeSeconds = 40f;
    [SerializeField] private float bonusTimeSecondsPerRoundCleared = 12f;
    [Tooltip("Cuánto más rápido corre el reloj cada vez que sube la dificultad (0.15 = 15% más rápido).")]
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

    void Awake()
    {
        if (MinigameManager.Instance != null)
            MinigameManager.Instance.RegisterController(this);

        if (hudView != null)
            hudView.BindQuitAction(AbandonMinigame);
    }

    void Start()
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

    public void AbandonMinigame()
    {
        if (!isRunning) return;
        FinishGame();
    }

    void Update()
    {
        if (!isRunning) return;

        timeRemaining -= Time.deltaTime * timeDrainMultiplier;

        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            if (hudView != null) hudView.UpdateTimer(timeRemaining);

            isRunning = false;
            FinishGame();
            return;
        }

        if (hudView != null) hudView.UpdateTimer(timeRemaining);
    }

    int MaxPairsAvailable() => Mathf.Min(maxPairCount, availableCardIcons.Length);

    void StartRound()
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

        if (gridScaler != null)
        {
            gridScaler.FitGridToScreen();
        }
    }

    void LayoutCards()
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

    List<Sprite> BuildShuffledDeck(int pairCount)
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

    void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    void HandleCardTapped(MemoryCardTapHandler card)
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

    IEnumerator ResolvePairRoutine(MemoryCardTapHandler first, MemoryCardTapHandler second)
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
            if (hudView != null)
                hudView.ShowCombo(0);

            first.ShakeMismatch();
            second.ShakeMismatch();

            yield return new WaitForSeconds(mismatchDelaySeconds);

            first.SetFaceUp(false);
            second.SetFaceUp(false);
        }

        inputLocked = false;
    }

    void AdvanceRound()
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

    int CalculateCoinsSoFar() => pointsPerCoin > 0 ? score / pointsPerCoin : 0;

    void ClearBoard()
    {
        for (int i = 0; i < spawnedCards.Count; i++)
        {
            if (spawnedCards[i] != null)
                Destroy(spawnedCards[i].gameObject);
        }
        spawnedCards.Clear();
    }

    void FinishGame()
    {
        float duration = Time.time - startTime;
        int coinsEarned = CalculateCoinsSoFar();

        Debug.Log($"[MemoryMatch] Partida finalizada. Score: {score} | Ronda alcanzada: {roundNumber} " + $"(pares por ronda: {currentPairCount}) | Monedas: {coinsEarned} | Duración: {duration:F1}s");

        MinigameResult result = new MinigameResult(minigameID, score, coinsEarned, duration, score > 0);
        OnMinigameCompleted?.Invoke(result);
    }
}