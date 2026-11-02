using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MinesweeperController : MonoBehaviour, IMinigameController
{
    public event Action<MinigameResult> OnMinigameCompleted;

    [Header("Arquitectura Local")]
    [SerializeField] private MinigameHUDView hudView;
    [SerializeField] private Transform boardParent;
    [SerializeField] private MinesweeperCellHandler cellPrefab;
    [SerializeField] private WorldGridOrthographicScaler gridScaler;

    [Header("Tablero")]
    [SerializeField] private int rows = 9;
    [SerializeField] private int columns = 9;
    [SerializeField] private int mineCount = 10;
    [SerializeField] private Vector2 cellSpacing = new Vector2(1f, 1f);

    [Header("Balance de Recompensas")]
    [SerializeField] private int pointsPerSafeCell = 10;
    [SerializeField] private int pointsPerBoardCleared = 200;
    [SerializeField] private int pointsPerCoin = 100;

    [Header("Audio")]
    [SerializeField] private AudioClip cellSound;

    private string minigameID = "minesweeper";
    private MinesweeperCellHandler[,] grid;
    private bool[,] mines;
    private int[,] adjacentCounts;
    private readonly List<MinesweeperCellHandler> spawnedCells = new List<MinesweeperCellHandler>();

    private int score;
    private int revealedSafeCells;
    private int totalSafeCells;
    private bool minesPlaced;
    private bool isRunning;
    private bool boardLocked;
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
            Initialize(new MinigameInitData("minesweeper_debug", 1f, null));
            StartMinigame();
        }
    }

    public void Initialize(MinigameInitData data)
    {
        minigameID = string.IsNullOrEmpty(data.MinigameID) ? "minesweeper" : data.MinigameID;
        score = 0;

        if (hudView != null) hudView.ResetHUD();
    }

    public void StartMinigame()
    {
        isRunning = true;
        startTime = Time.time;
        BuildBoard();
    }

    public void EndMinigame()
    {
        isRunning = false;
        StopAllCoroutines();
        ClearBoard();
    }

    public void AbandonMinigame()
    {
        if (!isRunning) return;
        FinishGame();
    }

    void BuildBoard()
    {
        ClearBoard();

        minesPlaced = false;
        boardLocked = false;
        revealedSafeCells = 0;
        totalSafeCells = rows * columns - mineCount;

        grid = new MinesweeperCellHandler[rows, columns];
        mines = new bool[rows, columns];
        adjacentCounts = new int[rows, columns];

        float startX = -(columns - 1) * cellSpacing.x * 0.5f;
        float startY = (rows - 1) * cellSpacing.y * 0.5f;

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                MinesweeperCellHandler cell = Instantiate(cellPrefab, boardParent);
                cell.Setup(r, c);
                cell.OnCellTapped += HandleCellTapped;
                cell.OnCellHeld += HandleCellHeld;

                Vector3 localOffset = new Vector3(startX + c * cellSpacing.x, startY - r * cellSpacing.y, 0f);
                cell.transform.position = boardParent.position + localOffset;

                grid[r, c] = cell;
                spawnedCells.Add(cell);
            }
        }

        if (gridScaler != null)
        {
            gridScaler.FitGridToScreen();
        }
    }

    void PlaceMines(int safeRow, int safeCol)
    {
        int totalCells = rows * columns;
        int cap = Mathf.Min(mineCount, totalCells - 1);
        int placed = 0;

        while (placed < cap)
        {
            int r = UnityEngine.Random.Range(0, rows);
            int c = UnityEngine.Random.Range(0, columns);

            bool isSafeZone = Mathf.Abs(r - safeRow) <= 1 && Mathf.Abs(c - safeCol) <= 1;
            if (isSafeZone || mines[r, c]) continue;

            mines[r, c] = true;
            placed++;
        }

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                if (!mines[r, c])
                    adjacentCounts[r, c] = CountAdjacentMines(r, c);
            }
        }

        totalSafeCells = totalCells - placed;
        minesPlaced = true;
    }

    int CountAdjacentMines(int row, int col)
    {
        int count = 0;
        for (int dr = -1; dr <= 1; dr++)
        {
            for (int dc = -1; dc <= 1; dc++)
            {
                if (dr == 0 && dc == 0) continue;

                int r = row + dr, c = col + dc;
                if (r < 0 || r >= rows || c < 0 || c >= columns) continue;
                if (mines[r, c]) count++;
            }
        }
        return count;
    }

    void HandleCellTapped(MinesweeperCellHandler cell)
    {
        if (!isRunning || boardLocked || cell.IsFlagged || cell.IsRevealed) return;

        AudioManager.Play(cellSound);

        if (!minesPlaced)
            PlaceMines(cell.Row, cell.Column);

        if (mines[cell.Row, cell.Column])
        {
            boardLocked = true;
            cell.RevealAsMine();
            StartCoroutine(LoseRoutine());
            return;
        }

        RevealFloodFill(cell.Row, cell.Column);
        CheckWinCondition();
    }

    void HandleCellHeld(MinesweeperCellHandler cell)
    {
        if (!isRunning || boardLocked || cell.IsRevealed || !minesPlaced) return;

        AudioManager.Play(cellSound);
        cell.SetFlagged(!cell.IsFlagged);
    }

    void RevealCell(int row, int col)
    {
        MinesweeperCellHandler cell = grid[row, col];
        if (cell.IsRevealed || mines[row, col]) return;

        cell.RevealAsNumber(adjacentCounts[row, col]);
        revealedSafeCells++;
        score += pointsPerSafeCell;
    }

    void RevealFloodFill(int startRow, int startCol)
    {
        Queue<(int row, int col)> pending = new Queue<(int, int)>();
        pending.Enqueue((startRow, startCol));

        while (pending.Count > 0)
        {
            (int row, int col) = pending.Dequeue();
            MinesweeperCellHandler cell = grid[row, col];

            if (cell.IsRevealed || mines[row, col]) continue;

            RevealCell(row, col);

            if (adjacentCounts[row, col] == 0)
            {
                for (int dr = -1; dr <= 1; dr++)
                {
                    for (int dc = -1; dc <= 1; dc++)
                    {
                        if (dr == 0 && dc == 0) continue;

                        int r = row + dr, c = col + dc;
                        if (r < 0 || r >= rows || c < 0 || c >= columns) continue;
                        if (!grid[r, c].IsRevealed)
                            pending.Enqueue((r, c));
                    }
                }
            }
        }

        if (hudView != null) hudView.UpdateScore(score);
    }

    void CheckWinCondition()
    {
        if (revealedSafeCells < totalSafeCells) return;

        boardLocked = true;
        score += pointsPerBoardCleared;

        if (hudView != null)
        {
            hudView.UpdateScore(score);
            hudView.ShowCombo(1);
            hudView.UpdateCoins(CalculateCoinsSoFar());
        }

        StartCoroutine(WinRoutine());
    }

    IEnumerator WinRoutine()
    {
        yield return new WaitForSeconds(1f);
        BuildBoard();
    }

    IEnumerator LoseRoutine()
    {
        RevealAllMines();
        yield return new WaitForSeconds(1f);
        FinishGame();
    }

    void RevealAllMines()
    {
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < columns; c++)
            {
                if (mines[r, c] && !grid[r, c].IsRevealed)
                    grid[r, c].RevealAsMine();
            }
        }
    }

    int CalculateCoinsSoFar() => pointsPerCoin > 0 ? score / pointsPerCoin : 0;

    void ClearBoard()
    {
        for (int i = 0; i < spawnedCells.Count; i++)
        {
            if (spawnedCells[i] != null)
                Destroy(spawnedCells[i].gameObject);
        }
        spawnedCells.Clear();
    }

    void FinishGame()
    {
        isRunning = false;
        StopAllCoroutines();

        float duration = Time.time - startTime;
        int coinsEarned = CalculateCoinsSoFar();

        Debug.Log($"[Minesweeper] Partida finalizada. Score: {score} | Monedas: {coinsEarned} | Duración: {duration:F1}s");

        MinigameResult result = new MinigameResult(minigameID, score, coinsEarned, duration, score > 0);
        OnMinigameCompleted?.Invoke(result);
    }
}