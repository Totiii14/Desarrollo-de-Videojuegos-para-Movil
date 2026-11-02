using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ColorTapController : MonoBehaviour, IMinigameController
{
    public event Action<MinigameResult> OnMinigameCompleted;

    [Header("Arquitectura Local")]
    [SerializeField] private MinigameHUDView hudView;
    [SerializeField] private Transform boardParent;
    [SerializeField] private ColorHandler buttonPrefab;
    [SerializeField] private WorldGridOrthographicScaler gridScaler;
    [SerializeField] private MinigameEndgameModalView endgameModal;

    [Header("Paleta de colores")]
    [SerializeField]
    private Color[] colorPalette = new Color[]
    {
        Color.magenta, Color.cyan, Color.yellow, Color.green, Color.red, new Color(1f, 0.5f, 0f)
    };

    [Header("Grilla")]
    [SerializeField] private int minRows = 2;
    [SerializeField] private int maxRows = 6;
    [SerializeField] private int minColumns = 2;
    [SerializeField] private int maxColumns = 6;
    [SerializeField] private Vector2 cellSpacing = new Vector2(1.1f, 1.1f);

    [Header("Tiempo límite")]
    [SerializeField] private float startingTimeSeconds = 30f;
    [SerializeField] private float bonusTimeSecondsPerRoundCleared = 8f;
    [SerializeField] private float reviveTimeBonus = 10f;

    [Header("Balance")]
    [Range(0f, 1f)]
    [SerializeField] private float coinChancePerRound = 0.65f;

    [Header("Audio")]
    [SerializeField] private AudioClip tapSound;

    private string minigameID = "color_tap";
    private readonly List<ColorHandler> spawnedPous = new List<ColorHandler>();

    private int score;
    private int coinsEarned;
    private int roundNumber;
    private int initialMinCountThisRound;
    private float timeRemaining;
    private bool isRunning;
    private bool inputLocked;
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
            Initialize(new MinigameInitData("color_tap_debug", 1f, null));
            StartMinigame();
        }
    }

    public void Initialize(MinigameInitData data)
    {
        minigameID = string.IsNullOrEmpty(data.MinigameID) ? "color_tap" : data.MinigameID;
        score = 0;
        coinsEarned = 0;
        roundNumber = 0;
        timeRemaining = startingTimeSeconds;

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

        if (endgameModal != null)
            endgameModal.Open(EndgameDisplayMode.Defeat, score, coinsEarned);
        else
            ConfirmGameOverAndExit(coinsEarned);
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

        EndMinigame();

        if (endgameModal != null)
            endgameModal.ResetState();

        ConfirmGameOverAndExit(coinsEarned);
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

        timeRemaining -= Time.deltaTime;

        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            if (hudView != null)
                hudView.UpdateTimer(timeRemaining);

            PauseForGameOver();
            return;
        }

        if (hudView != null)
            hudView.UpdateTimer(timeRemaining);
    }

    private void StartRound()
    {
        roundNumber++;
        ClearBoard();
        inputLocked = false;

        int rows = UnityEngine.Random.Range(minRows, maxRows + 1);
        int columns = UnityEngine.Random.Range(minColumns, maxColumns + 1);
        int total = rows * columns;

        List<int> groups = BuildBalancedGroups(total);

        int countA = 0, countB = 0;
        for (int i = 0; i < groups.Count; i++)
        {
            if (groups[i] == 0) countA++;
            else countB++;
        }
        initialMinCountThisRound = Mathf.Min(countA, countB);

        PickRoundColors(out Color roundColorA, out Color roundColorB);

        for (int i = 0; i < total; i++)
        {
            ColorHandler pou = Instantiate(buttonPrefab, boardParent);
            pou.Setup(groups[i], roundColorA, roundColorB);
            pou.OnPouTapped += HandlePouTapped;
            spawnedPous.Add(pou);
        }

        LayoutGrid(rows, columns);

        if (gridScaler != null) gridScaler.FitGridToScreen();
    }

    private void PickRoundColors(out Color colorA, out Color colorB)
    {
        if (colorPalette == null || colorPalette.Length < 2)
        {
            colorA = Color.magenta;
            colorB = Color.cyan;
            return;
        }

        int indexA = UnityEngine.Random.Range(0, colorPalette.Length);
        int indexB;
        do
        {
            indexB = UnityEngine.Random.Range(0, colorPalette.Length);
        }
        while (indexB == indexA);

        colorA = colorPalette[indexA];
        colorB = colorPalette[indexB];
    }

    private List<int> BuildBalancedGroups(int total)
    {
        List<int> groups;
        do
        {
            groups = new List<int>(total);
            for (int i = 0; i < total; i++)
                groups.Add(UnityEngine.Random.value < 0.5f ? 0 : 1);
        }
        while (total > 1 && AllSameGroup(groups));

        return groups;
    }

    private bool AllSameGroup(List<int> groups)
    {
        for (int i = 1; i < groups.Count; i++)
        {
            if (groups[i] != groups[0]) return false;
        }
        return true;
    }

    private void LayoutGrid(int rows, int columns)
    {
        float startX = -(columns - 1) * cellSpacing.x * 0.5f;
        float startY = (rows - 1) * cellSpacing.y * 0.5f;

        for (int i = 0; i < spawnedPous.Count; i++)
        {
            int col = i % columns;
            int row = i / columns;
            Vector3 localOffset = new Vector3(startX + col * cellSpacing.x, startY - row * cellSpacing.y, 0f);
            spawnedPous[i].transform.position = boardParent.position + localOffset;
        }
    }

    private void HandlePouTapped(ColorHandler pou)
    {
        if (!isRunning || inputLocked) return;

        AudioManager.Play(tapSound);
        pou.ToggleGroup();

        int countA = 0, countB = 0;
        for (int i = 0; i < spawnedPous.Count; i++)
        {
            if (spawnedPous[i].ColorGroup == 0) countA++;
            else countB++;
        }

        if (countA == 0 || countB == 0)
        {
            inputLocked = true;
            StartCoroutine(CompleteRoundRoutine());
        }
    }

    private IEnumerator CompleteRoundRoutine()
    {
        score += initialMinCountThisRound;

        if (UnityEngine.Random.value < coinChancePerRound)
            coinsEarned++;

        timeRemaining += bonusTimeSecondsPerRoundCleared;

        if (hudView != null)
        {
            hudView.UpdateScore(score);
            hudView.UpdateCoins(coinsEarned);
            hudView.UpdateTimer(timeRemaining);
            hudView.ShowCombo(roundNumber);
        }

        yield return new WaitForSeconds(0.5f);
        StartRound();
    }

    private void ClearBoard()
    {
        for (int i = 0; i < spawnedPous.Count; i++)
        {
            if (spawnedPous[i] != null)
                Destroy(spawnedPous[i].gameObject);
        }
        spawnedPous.Clear();
    }
}