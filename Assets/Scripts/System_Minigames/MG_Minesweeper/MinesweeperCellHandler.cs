using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;
using TMPro;

[DisallowMultipleComponent]
public class MinesweeperCellHandler : MonoBehaviour
{
    [Header("Referencias Visuales")]
    [SerializeField] private SpriteRenderer coveredRenderer;
    [SerializeField] private SpriteRenderer revealedBackgroundRenderer;
    [SerializeField] private TMP_Text numberText;
    [SerializeField] private SpriteRenderer mineIconRenderer;
    [SerializeField] private SpriteRenderer flagIconRenderer;

    [Header("Detección de Toque")]
    [SerializeField] private float hitRadius = 0.5f;
    [Tooltip("Mantener presionado más que esto = marcar bandera")]
    [SerializeField] private float holdDurationThreshold = 0.4f;

    [Header("Paleta de Números")]
    [SerializeField]
    private Color[] numberColors = new Color[]
    {
        Color.white,
        Color.blue,
        Color.green,
        Color.red,
        new Color(0.3f, 0f, 0.5f),
        new Color(0.5f, 0f, 0f),
        Color.cyan,
        Color.black,
        Color.gray
    };

    public event Action<MinesweeperCellHandler> OnCellTapped;
    public event Action<MinesweeperCellHandler> OnCellHeld;

    public int Row { get; private set; }
    public int Column { get; private set; }
    public bool IsRevealed { get; private set; }
    public bool IsFlagged { get; private set; }

    // Registro estático compartido sin asignación dinámica de memoria
    private static readonly List<MinesweeperCellHandler> ActiveCells = new List<MinesweeperCellHandler>(100);

    private bool isInteractable = true;
    private bool isPressCandidate;
    private float pressStartTime;
    private Camera cachedCam;

    private Camera ActiveCam
    {
        get
        {
            if (cachedCam == null || !cachedCam.gameObject.activeInHierarchy)
                cachedCam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
            return cachedCam;
        }
    }

    private void Awake()
    {
        if (flagIconRenderer != null && coveredRenderer != null)
        {
            Vector3 pos = flagIconRenderer.transform.localPosition;
            pos.z = coveredRenderer.transform.localPosition.z - 0.01f;
            flagIconRenderer.transform.localPosition = pos;
        }
    }

    private void OnEnable()
    {
        if (!ActiveCells.Contains(this))
            ActiveCells.Add(this);
    }

    private void OnDisable()
    {
        ActiveCells.Remove(this);
        isPressCandidate = false;
    }

    public void Setup(int row, int column)
    {
        Row = row;
        Column = column;
        IsRevealed = false;
        IsFlagged = false;
        isInteractable = true;
        isPressCandidate = false;

        if (coveredRenderer != null) coveredRenderer.enabled = true;
        if (revealedBackgroundRenderer != null) revealedBackgroundRenderer.enabled = false;
        if (numberText != null) numberText.SetText(string.Empty);
        if (mineIconRenderer != null) mineIconRenderer.enabled = false;
        if (flagIconRenderer != null) flagIconRenderer.enabled = false;

        transform.DOKill();
        transform.localScale = Vector3.one;
    }

    public void SetInteractable(bool value)
    {
        isInteractable = value;
    }

    public void SetFlagged(bool flagged)
    {
        IsFlagged = flagged;

        if (flagIconRenderer != null) flagIconRenderer.enabled = flagged;

        transform.DOKill();
        transform.DOPunchScale(Vector3.one * 0.15f, 0.2f, 4, 0.6f);
    }

    /// <summary>
    /// Restablece la celda si fue una mina detonada y el jugador revivió con un anuncio.
    /// </summary>
    public void RestoreFromMineDetonation()
    {
        IsRevealed = false;
        isInteractable = true;

        if (mineIconRenderer != null) mineIconRenderer.enabled = false;
        if (revealedBackgroundRenderer != null) revealedBackgroundRenderer.enabled = false;
        if (coveredRenderer != null) coveredRenderer.enabled = true;

        SetFlagged(true);
    }

    public void RevealAsNumber(int adjacentMines)
    {
        IsRevealed = true;
        isInteractable = false;

        if (coveredRenderer != null) coveredRenderer.enabled = false;
        if (revealedBackgroundRenderer != null) revealedBackgroundRenderer.enabled = true;
        if (flagIconRenderer != null) flagIconRenderer.enabled = false;

        if (numberText != null)
        {
            if (adjacentMines > 0)
            {
                numberText.SetText("{0}", adjacentMines);
                int colorIndex = Mathf.Clamp(adjacentMines, 0, numberColors.Length - 1);
                numberText.color = numberColors[colorIndex];
            }
            else
            {
                numberText.SetText(string.Empty);
            }
        }

        transform.DOKill();
        transform.localScale = Vector3.one * 0.8f;
        transform.DOScale(1f, 0.15f).SetEase(Ease.OutBack);
    }

    public void RevealAsMine()
    {
        IsRevealed = true;
        isInteractable = false;

        if (coveredRenderer != null) coveredRenderer.enabled = false;
        if (revealedBackgroundRenderer != null) revealedBackgroundRenderer.enabled = true;
        if (flagIconRenderer != null) flagIconRenderer.enabled = false;
        if (mineIconRenderer != null) mineIconRenderer.enabled = true;

        transform.DOKill();
        transform.DOPunchScale(Vector3.one * 0.3f, 0.3f, 6, 0.7f);
    }

    private void Update()
    {
        if (!isInteractable || IsRevealed || Pointer.current == null) return;

        if (Pointer.current.press.wasPressedThisFrame)
        {
            Vector2 touchWorld = GetPointerWorldPosition();
            if (IsBestCandidateForTouch(touchWorld))
            {
                isPressCandidate = true;
                pressStartTime = Time.time;
            }
        }
        else if (isPressCandidate && Pointer.current.press.wasReleasedThisFrame)
        {
            float duration = Time.time - pressStartTime;
            isPressCandidate = false;

            if (duration >= holdDurationThreshold)
                OnCellHeld?.Invoke(this);
            else
                OnCellTapped?.Invoke(this);
        }
        else if (isPressCandidate && !Pointer.current.press.isPressed)
        {
            isPressCandidate = false;
        }
    }

    private Vector2 GetPointerWorldPosition()
    {
        Camera cam = ActiveCam;
        if (cam == null) return Vector2.zero;

        Vector2 ptrPos = Pointer.current.position.ReadValue();
        float distToPlane = -cam.transform.position.z;
        Vector3 world = cam.ScreenToWorldPoint(new Vector3(ptrPos.x, ptrPos.y, distToPlane));
        return new Vector2(world.x, world.y);
    }

    private bool IsBestCandidateForTouch(Vector2 touchPos)
    {
        float myDist = Vector2.Distance((Vector2)transform.position, touchPos);
        if (myDist > hitRadius) return false;

        // Comprobación Zero-Alloc utilizando la lista estática activa
        for (int i = 0; i < ActiveCells.Count; i++)
        {
            MinesweeperCellHandler other = ActiveCells[i];
            if (other == this || !other.isInteractable || other.IsRevealed) continue;

            float otherDist = Vector2.Distance((Vector2)other.transform.position, touchPos);
            if (otherDist < other.hitRadius && otherDist < myDist)
                return false;
        }

        return true;
    }

    private void OnDestroy()
    {
        ActiveCells.Remove(this);
        transform.DOKill();
        OnCellTapped = null;
        OnCellHeld = null;
    }
}