using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class MinesweeperController : MonoBehaviour, IMinigameController
{
    public event Action<MinigameResult> OnMinigameCompleted;

    [Header("Arquitectura Local")]
    [SerializeField] private MinigameHUDView hudView;
    [SerializeField] private Transform boardParent;
    [SerializeField] private MinesweeperCellHandler cellPrefab;
    [SerializeField] private WorldGridOrthographicScaler gridScaler;
    [SerializeField] private MinigameEndgameModalView endgameModal;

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
    private MinesweeperCellHandler lastDetonatedCell;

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
        else
        {
            Debug.LogError("[MinesweeperController] No se encontró MinigameEndgameModalView en la jerarquía.");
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
            Initialize(new MinigameInitData("minesweeper_debug", 1f, null));
            StartMinigame();
        }
    }

    public void Initialize(MinigameInitData data)
    {
        minigameID = string.IsNullOrEmpty(data.MinigameID) ? "minesweeper" : data.MinigameID;
        score = 0;
        revealedSafeCells = 0;
        lastDetonatedCell = null;

        if (hudView != null) hudView.ResetHUD();
        if (endgameModal != null) endgameModal.ResetState();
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

    public void PauseForGameOver()
    {
        if (!isRunning) return;
        isRunning = false;
        boardLocked = true;

        int finalCoins = CalculateCoinsSoFar();

        if (endgameModal != null)
            endgameModal.Open(EndgameDisplayMode.Defeat, score, finalCoins);
        else
            ConfirmGameOverAndExit(finalCoins);
    }

    public void ResumeFromRevive()
    {
        isRunning = true;
        boardLocked = false;

        // Desactivar la mina que causó la derrota y marcarla con bandera segura
        if (lastDetonatedCell != null)
        {
            mines[lastDetonatedCell.Row, lastDetonatedCell.Column] = false;
            lastDetonatedCell.SetFlagged(true);
            lastDetonatedCell = null;
        }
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
        EndMinigame();
        float duration = Time.time - startTime;
        MinigameResult result = new MinigameResult(minigameID, score, finalCoins, duration, score > 0);
        OnMinigameCompleted?.Invoke(result);
    }

    private void BuildBoard()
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

    private void PlaceMines(int safeRow, int safeCol)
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

    private int CountAdjacentMines(int row, int col)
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

    private void HandleCellTapped(MinesweeperCellHandler cell)
    {
        if (!isRunning || boardLocked || cell.IsFlagged || cell.IsRevealed) return;

        if (cellSound != null) AudioManager.Play(cellSound);

        if (!minesPlaced)
            PlaceMines(cell.Row, cell.Column);

        if (mines[cell.Row, cell.Column])
        {
            lastDetonatedCell = cell;
            cell.RevealAsMine();
            PauseForGameOver();
            return;
        }

        RevealFloodFill(cell.Row, cell.Column);
        CheckWinCondition();
    }

    private void HandleCellHeld(MinesweeperCellHandler cell)
    {
        if (!isRunning || boardLocked || cell.IsRevealed || !minesPlaced) return;

        if (cellSound != null) AudioManager.Play(cellSound);
        cell.SetFlagged(!cell.IsFlagged);
    }

    private void RevealCell(int row, int col)
    {
        MinesweeperCellHandler cell = grid[row, col];
        if (cell.IsRevealed || mines[row, col]) return;

        cell.RevealAsNumber(adjacentCounts[row, col]);
        revealedSafeCells++;
        score += pointsPerSafeCell;
    }

    private void RevealFloodFill(int startRow, int startCol)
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

    private void CheckWinCondition()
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

    private IEnumerator WinRoutine()
    {
        yield return new WaitForSeconds(1f);
        BuildBoard();
    }

    private int CalculateCoinsSoFar() => pointsPerCoin > 0 ? score / pointsPerCoin : 0;

    private void ClearBoard()
    {
        for (int i = 0; i < spawnedCells.Count; i++)
        {
            if (spawnedCells[i] != null)
            {
                spawnedCells[i].OnCellTapped -= HandleCellTapped;
                spawnedCells[i].OnCellHeld -= HandleCellHeld;
                Destroy(spawnedCells[i].gameObject);
            }
        }
        spawnedCells.Clear();
    }
}