using System;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class BlockBlastController : MonoBehaviour, IMinigameController
{
    public event Action<MinigameResult> OnMinigameCompleted;

    [Header("Arquitectura Local")]
    [SerializeField] private BoardGridView gridView;
    [SerializeField] private MinigameHUDView hudView;
    [SerializeField] private BlockDatabase database;
    [SerializeField] private ShapeDragHandler[] deckSlots;

    [Header("Layout Responsivo")]
    [SerializeField] private DeckViewportAnchor deckAnchor;
    [SerializeField] private WorldGridOrthographicScaler gridScaler;

    [Header("Balance de Recompensas")]
    [Tooltip("Puntos requeridos para generar 1 moneda")]
    [SerializeField] private int pointsPerCoin = 100;

    [Header("Audio")]
    [SerializeField] private AudioClip placeSound;

    private BoardGridModel gridModel;
    private string minigameID = "block_blast";
    private int score;
    private int coinsFromCombos;
    private int comboChain;
    private float startTime;
    private bool isRunning;

    private int lastPreviewX = -1;
    private int lastPreviewY = -1;
    private ShapeDragHandler lastHoveredHandler = null;

    private readonly List<BlockShapeData> currentAvailableShapes = new List<BlockShapeData>(3);

    void OnEnable()
    {
        if (gridScaler != null && deckAnchor != null)
        {
            gridScaler.OnGridFitted += deckAnchor.ForceSyncWithViewport;
        }
    }

    void OnDisable()
    {
        if (gridScaler != null && deckAnchor != null)
        {
            gridScaler.OnGridFitted -= deckAnchor.ForceSyncWithViewport;
        }
    }

    public void Initialize(MinigameInitData data)
    {
        minigameID = string.IsNullOrEmpty(data.MinigameID) ? "block_blast" : data.MinigameID;
        score = 0;
        coinsFromCombos = 0;
        comboChain = 0;
        lastPreviewX = -1;
        lastPreviewY = -1;
        lastHoveredHandler = null;

        gridModel.ResetBoard();
        if (gridView != null) gridView.ClearAllVisuals();
        if (hudView != null) hudView.ResetHUD();

        if (gridScaler != null)
        {
            gridScaler.FitGridToScreen();
        }

        if (deckAnchor != null)
        {
            deckAnchor.ForceSyncWithViewport();
        }
    }






    void Awake()
    {
        gridModel = new BoardGridModel();

        if (MinigameManager.Instance != null)
            MinigameManager.Instance.RegisterController(this);

        for (int i = 0; i < deckSlots.Length; i++)
        {
            deckSlots[i].OnDragUpdated += HandleShapeHover;
            deckSlots[i].OnDragEnded += HandleShapeDrop;
        }

        if (hudView != null)
        {
            hudView.BindQuitAction(AbandonMinigame);
        }
    }

    void Start()
    {
        if (MinigameManager.Instance == null)
        {
            Initialize(new MinigameInitData("block_blast_debug", 1f, null));
            StartMinigame();
        }
    }


    public void StartMinigame()
    {
        isRunning = true;
        startTime = Time.time;
        RefillDeck();
        Debug.Log("[BlockBlast] Partida iniciada.");
    }

    public void EndMinigame()
    {
        isRunning = false;
        if (gridView != null) gridView.KillAllTweens();
        for (int i = 0; i < deckSlots.Length; i++)
        {
            if (deckSlots[i] != null) deckSlots[i].transform.DOKill();
        }
    }

    public void AbandonMinigame()
    {
        if (!isRunning) return;

        Debug.Log("[BlockBlast] El jugador abandonó voluntariamente la partida.");
        FinishGame(wasAbandoned: true);
    }

    void HandleShapeHover(ShapeDragHandler handler, Vector2 worldPos)
    {
        if (!isRunning || gridView == null) return;

        if (gridView.TryGetGridCoordinates(worldPos, out int gridX, out int gridY))
        {
            if (gridX == lastPreviewX && gridY == lastPreviewY && handler == lastHoveredHandler) return;

            gridView.ClearPreview();

            if (gridModel.CanPlace(handler.CurrentShape, gridX, gridY))
                gridView.ShowPreview(handler.CurrentShape, gridX, gridY);

            lastPreviewX = gridX;
            lastPreviewY = gridY;
            lastHoveredHandler = handler;
        }
        else if (lastPreviewX != -1)
        {
            gridView.ClearPreview();
            lastPreviewX = -1;
            lastPreviewY = -1;
            lastHoveredHandler = null;
        }
    }

    void HandleShapeDrop(ShapeDragHandler handler, Vector2 worldPos)
    {
        if (!isRunning || gridView == null) return;

        gridView.ClearPreview();
        lastPreviewX = -1;
        lastPreviewY = -1;
        lastHoveredHandler = null;

        if (gridView.TryGetGridCoordinates(worldPos, out int gridX, out int gridY) &&
            gridModel.CanPlace(handler.CurrentShape, gridX, gridY))
        {
            AudioManager.Play(placeSound);
            gridModel.PlaceShape(handler.CurrentShape, gridX, gridY);
            gridView.BakeShapeVisuals(handler.CurrentShape, gridX, gridY);

            score += handler.CurrentShape.baseScore;

            handler.ClearCurrentVisuals();
            handler.gameObject.SetActive(false);
            currentAvailableShapes.Remove(handler.CurrentShape);

            gridModel.EvaluateLines(out var rows, out var cols);
            int linesCleared = rows.Count + cols.Count;

            if (linesCleared > 0)
            {
                comboChain++;
                int pointsGained = (linesCleared * 100) * comboChain;
                score += pointsGained;
                coinsFromCombos += linesCleared * comboChain;

                gridView.AnimateLineClears(rows, cols);
                if (hudView != null) hudView.ShowCombo(comboChain);
            }
            else
            {
                comboChain = 0;
                if (hudView != null) hudView.ShowCombo(0);
            }

            if (hudView != null)
            {
                hudView.UpdateScore(score);
                int totalCoinsSoFar = coinsFromCombos + (pointsPerCoin > 0 ? score / pointsPerCoin : 0);
                hudView.UpdateCoins(totalCoinsSoFar);
            }

            if (currentAvailableShapes.Count == 0)
            {
                comboChain = 0;
                if (hudView != null) hudView.ShowCombo(0);
                RefillDeck();
            }

            CheckGameOver();
        }
        else
        {
            handler.ReturnToStart();
        }
    }

    void RefillDeck()
    {
        currentAvailableShapes.Clear();
        for (int i = 0; i < deckSlots.Length; i++)
        {
            BlockShapeData newShape = database.GetRandomShape(currentAvailableShapes);
            deckSlots[i].Setup(newShape);
            deckSlots[i].gameObject.SetActive(true);
            currentAvailableShapes.Add(newShape);
        }
    }

    void CheckGameOver()
    {
        if (!gridModel.HasAnyValidMove(currentAvailableShapes))
        {
            FinishGame(wasAbandoned: false);
        }
    }

    void FinishGame(bool wasAbandoned)
    {
        float duration = Time.time - startTime;
        int coinsFromScore = pointsPerCoin > 0 ? score / pointsPerCoin : 0;
        int totalCoinsEarned = coinsFromCombos + coinsFromScore;

        string reason = wasAbandoned ? "ABANDONO MANUAL" : "SIN MOVIMIENTOS DISPONIBLES";

        Debug.Log($"<color=cyan>[BlockBlast] FINALIZANDO PARTIDA ({reason})</color>\n" +
                  $"• Puntuación Final: {score} pts\n" +
                  $"• Monedas por Puntos: {coinsFromScore}\n" +
                  $"• Monedas por Combos: {coinsFromCombos}\n" +
                  $"• TOTAL MONEDAS RECLAMADAS: {totalCoinsEarned}\n" +
                  $"• Duración: {duration:F1}s");

        MinigameResult result = new MinigameResult(minigameID, score, totalCoinsEarned, duration, score > 0);
        OnMinigameCompleted?.Invoke(result);
    }
}