using System;
using System.Collections.Generic;
using UnityEngine;

public class BlockBlastController : MonoBehaviour, IMinigameController
{
    public event Action<MinigameResult> OnMinigameCompleted;

    [Header("Arquitectura Local")]
    [SerializeField] private BoardGridView gridView;
    [SerializeField] private BlockDatabase database;
    [SerializeField] private ShapeDragHandler[] deckSlots; // Las 3 piezas disponibles

    private BoardGridModel gridModel;
    private string minigameID;
    private int score;
    private int coins;
    private int comboChain;
    private float startTime;
    private bool isRunning;

    private readonly List<BlockShapeData> currentAvailableShapes = new List<BlockShapeData>(3);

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
    }


    void Start()
    {
        // Arnés de diagnóstico: Si se prueba la escena suelta en el Editor
        if (MinigameManager.Instance == null)
        {
            Initialize(new MinigameInitData("debug_block_blast", 1f, null));
            StartMinigame();
        }
    }


    public void Initialize(MinigameInitData data)
    {
        minigameID = data.MinigameID;
        score = 0;
        coins = 0;
        comboChain = 0;
        gridModel.ResetBoard();
        gridView.ClearAllVisuals();

        // Extensión: Instanciar marioneta si se requiere, igual que en Flappy Bird
    }

    public void StartMinigame()
    {
        isRunning = true;
        startTime = Time.time;
        RefillDeck();
    }

    public void EndMinigame()
    {
        isRunning = false;
    }

    void HandleShapeHover(ShapeDragHandler handler, Vector2 worldPos)
    {
        if (!isRunning) return;
        gridView.ClearPreview();

        if (gridView.TryGetGridCoordinates(worldPos, out int gridX, out int gridY))
        {
            if (gridModel.CanPlace(handler.CurrentShape, gridX, gridY))
            {
                gridView.ShowPreview(handler.CurrentShape, gridX, gridY);
            }
        }
    }

    void HandleShapeDrop(ShapeDragHandler handler, Vector2 worldPos)
    {
        if (!isRunning) return;
        gridView.ClearPreview();

        if (gridView.TryGetGridCoordinates(worldPos, out int gridX, out int gridY) &&
            gridModel.CanPlace(handler.CurrentShape, gridX, gridY))
        {
            // 1. Colocar Pieza
            gridModel.PlaceShape(handler.CurrentShape, gridX, gridY);
            gridView.BakeShapeVisuals(handler.CurrentShape, gridX, gridY);

            score += handler.CurrentShape.baseScore;
            handler.gameObject.SetActive(false); // Consumir pieza
            currentAvailableShapes.Remove(handler.CurrentShape);

            // 2. Evaluar Líneas
            gridModel.EvaluateLines(out var rows, out var cols);
            int linesCleared = rows.Count + cols.Count;

            if (linesCleared > 0)
            {
                comboChain++;
                int pointsGained = (linesCleared * 100) * comboChain;
                score += pointsGained;
                coins += linesCleared * comboChain; // Economía Base

                // Efectos visuales DOTween
                gridView.AnimateLineClears(rows, cols);
            }
            else
            {
                comboChain = 0; // Rompe combo
            }

            // 3. Progreso de Flujo
            if (currentAvailableShapes.Count == 0) RefillDeck();

            CheckGameOver();
        }
        else
        {
            handler.ReturnToStart(); // Retorno elástico (Feedback de error)
        }
    }

    void RefillDeck()
    {
        currentAvailableShapes.Clear();
        for (int i = 0; i < deckSlots.Length; i++)
        {
            BlockShapeData newShape = database.GetRandomShape();
            deckSlots[i].Setup(newShape);
            deckSlots[i].gameObject.SetActive(true);
            currentAvailableShapes.Add(newShape);
        }
    }

    void CheckGameOver()
    {
        if (!gridModel.HasAnyValidMove(currentAvailableShapes))
        {
            EndMinigame();
            float duration = Time.time - startTime;
            MinigameResult result = new MinigameResult(minigameID, score, coins, duration, score > 0);
            OnMinigameCompleted?.Invoke(result);
        }
    }
}