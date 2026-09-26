using System;
using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;
using TMPro;

public class MinesweeperCellHandler : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private SpriteRenderer coveredRenderer;
    [SerializeField] private SpriteRenderer revealedBackgroundRenderer;
    [SerializeField] private TMP_Text numberText;
    [SerializeField] private SpriteRenderer mineIconRenderer;
    [SerializeField] private SpriteRenderer flagIconRenderer;

    [Header("Detección de toque")]
    [SerializeField] private float hitRadius = 0.5f;
    [Tooltip("Mantener presionado más que esto = marcar bandera. Menos = revelar.")]
    [SerializeField] private float holdDurationThreshold = 0.4f;

    [Header("Colores según cantidad de minas adyacentes (índice = número)")]
    [SerializeField] private Color[] numberColors = new Color[]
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

    bool isInteractable = true;
    bool isPressCandidate;
    float pressStartTime;
    Camera cachedCam;

    Camera ActiveCam
    {
        get
        {
            if (cachedCam == null || !cachedCam.gameObject.activeInHierarchy)
                cachedCam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
            return cachedCam;
        }
    }

    void Awake()
    {
        // Bomb ya se ve bien porque Covered se desactiva antes de mostrarla
        // (no compiten por el mismo espacio). Flag en cambio se prende con
        // Covered todavía activo, así que necesita quedar más cerca de la
        // cámara que Covered para no quedar tapada por ella.
        if (flagIconRenderer != null && coveredRenderer != null)
        {
            Vector3 pos = flagIconRenderer.transform.localPosition;
            pos.z = coveredRenderer.transform.localPosition.z - 0.01f;
            flagIconRenderer.transform.localPosition = pos;
        }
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
        if (numberText != null) numberText.text = "";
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

    public void RevealAsNumber(int adjacentMines)
    {
        IsRevealed = true;
        isInteractable = false;

        if (coveredRenderer != null) coveredRenderer.enabled = false;
        if (revealedBackgroundRenderer != null) revealedBackgroundRenderer.enabled = true;
        if (flagIconRenderer != null) flagIconRenderer.enabled = false;

        if (numberText != null)
        {
            numberText.text = adjacentMines > 0 ? adjacentMines.ToString() : "";
            int colorIndex = Mathf.Clamp(adjacentMines, 0, numberColors.Length - 1);
            numberText.color = numberColors[colorIndex];
        }

        transform.DOKill();
        transform.localScale = Vector3.one * 0.8f;
        transform.DOScale(Vector3.one, 0.15f).SetEase(Ease.OutBack);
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

    void Update()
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

    Vector2 GetPointerWorldPosition()
    {
        Camera cam = ActiveCam;
        if (cam == null) return Vector2.zero;

        Vector2 ptrPos = Pointer.current.position.ReadValue();
        float distToPlane = -cam.transform.position.z;
        Vector3 world = cam.ScreenToWorldPoint(new Vector3(ptrPos.x, ptrPos.y, distToPlane));
        return new Vector2(world.x, world.y);
    }

    bool IsBestCandidateForTouch(Vector2 touchPos)
    {
        float myDist = Vector2.Distance((Vector2)transform.position, touchPos);
        if (myDist > hitRadius) return false;

        MinesweeperCellHandler[] allCells = transform.parent != null
            ? transform.parent.GetComponentsInChildren<MinesweeperCellHandler>()
            : FindObjectsByType<MinesweeperCellHandler>(FindObjectsSortMode.None);

        for (int i = 0; i < allCells.Length; i++)
        {
            MinesweeperCellHandler other = allCells[i];
            if (other == this || !other.isInteractable || other.IsRevealed) continue;

            float otherDist = Vector2.Distance((Vector2)other.transform.position, touchPos);
            if (otherDist < other.hitRadius && otherDist < myDist)
                return false;
        }

        return true;
    }

    void OnDestroy()
    {
        transform.DOKill();
        OnCellTapped = null;
        OnCellHeld = null;
    }
}
