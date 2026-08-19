using System;
using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;

public class ShapeDragHandler : MonoBehaviour
{
    private static ShapeDragHandler activeDragger = null;

    [Header("Prefab de Bloque para la Pieza")]
    [SerializeField] private SpriteRenderer blockVisualPrefab;

    [Header("Configuración de Arrastre")]
    [SerializeField] private float verticalOffsetMobile = 1.5f;
    [SerializeField] private float dragScaleMultiplier = 1.15f;
    [SerializeField] private float animationDuration = 0.2f;
    [SerializeField] private float blockSpacing = 0.55f;
    [SerializeField] private Vector3 restScale = Vector3.one * 0.6f;

    public event Action<ShapeDragHandler> OnDragStarted;
    public event Action<ShapeDragHandler, Vector2> OnDragUpdated;
    public event Action<ShapeDragHandler, Vector2> OnDragEnded;

    public BlockShapeData CurrentShape { get; private set; }

    private Vector3 startWorldPos;
    private bool isDragging;
    private Camera mainCam;

    void Awake()
    {
        mainCam = Camera.main;
        startWorldPos = transform.position;
    }

    public void Setup(BlockShapeData shape)
    {
        CurrentShape = shape;
        transform.DOKill();
        transform.position = startWorldPos;
        transform.localScale = restScale;

        for (int i = transform.childCount - 1; i >= 0; i--)
            Destroy(transform.GetChild(i).gameObject);

        if (shape == null) return;

        var offsets = shape.LocalOffsets;
        for (int i = 0; i < offsets.Count; i++)
        {
            SpriteRenderer block = Instantiate(blockVisualPrefab, transform);
            block.transform.localPosition = new Vector3(
                offsets[i].x * blockSpacing,
                offsets[i].y * blockSpacing,
                0f);

            if (shape.cellSprite != null)
            {
                block.sprite = shape.cellSprite;
                block.material = shape.cellMaterial;
            } 
            block.color = shape.shapeColor;
        }
    }

    void Update()
    {
        if (Pointer.current == null || CurrentShape == null) return;

        // Si ya hay un slot arrastrándose y no es este, salir
        if (activeDragger != null && activeDragger != this) return;

        if (Pointer.current.press.wasPressedThisFrame && activeDragger == null)
        {
            Vector2 ptrPos = Pointer.current.position.ReadValue();
            Vector3 worldPos = mainCam.ScreenToWorldPoint(new Vector3(ptrPos.x, ptrPos.y, -mainCam.transform.position.z));
            Vector2 touch2D = new Vector2(worldPos.x, worldPos.y);

            // Verificamos si este slot es el MÁS CERCANO de todos los activos en pantalla
            if (IsBestCandidateForTouch(touch2D))
            {
                BeginDrag();
            }
        }
        else if (isDragging && Pointer.current.press.isPressed)
        {
            UpdateDrag();
        }
        else if (isDragging && Pointer.current.press.wasReleasedThisFrame)
        {
            EndDrag();
        }
    }

    bool IsBestCandidateForTouch(Vector2 touchPos)
    {
        float myDist = Vector2.Distance((Vector2)transform.position, touchPos);
        float myRadius = CurrentShape.HitRadius * transform.localScale.x;

        if (myDist > myRadius) return false;

        // Comparamos contra todos los slots del deck para resolver empates y proximidad relativa
        var allHandlers = transform.parent != null
            ? transform.parent.GetComponentsInChildren<ShapeDragHandler>()
            : FindObjectsByType<ShapeDragHandler>(FindObjectsSortMode.None);

        for (int i = 0; i < allHandlers.Length; i++)
        {
            ShapeDragHandler other = allHandlers[i];
            if (other == this || other.CurrentShape == null || !other.gameObject.activeInHierarchy) continue;

            float otherDist = Vector2.Distance((Vector2)other.transform.position, touchPos);
            float otherRadius = other.CurrentShape.HitRadius * other.transform.localScale.x;

            // Si el otro slot está más cerca del dedo que yo, este slot cede la prioridad
            if (otherDist < otherRadius && otherDist < myDist)
            {
                return false;
            }
        }

        return true;
    }

    void BeginDrag()
    {
        isDragging = true;
        activeDragger = this;
        OnDragStarted?.Invoke(this);

        transform.DOKill();
        transform.DOScale(restScale * dragScaleMultiplier, animationDuration).SetEase(Ease.OutBack);
    }

    void UpdateDrag()
    {
        Vector2 ptrPos = Pointer.current.position.ReadValue();
        Vector3 worldPos = mainCam.ScreenToWorldPoint(new Vector3(ptrPos.x, ptrPos.y, -mainCam.transform.position.z));

        worldPos.y += verticalOffsetMobile;
        worldPos.z = 0f;
        transform.position = worldPos;

        OnDragUpdated?.Invoke(this, worldPos);
    }

    void EndDrag()
    {
        isDragging = false;
        activeDragger = null;

        transform.DOKill();
        transform.DOScale(restScale, animationDuration).SetEase(Ease.OutQuad);
        OnDragEnded?.Invoke(this, transform.position);
    }

    public void ReturnToStart()
    {
        transform.DOKill();
        transform.DOMove(startWorldPos, animationDuration).SetEase(Ease.OutCubic);
    }

    void OnDestroy()
    {
        if (activeDragger == this) activeDragger = null;
        OnDragStarted = null;
        OnDragUpdated = null;
        OnDragEnded = null;
        transform.DOKill();
    }
}