using System;
using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;

public class ShapeDragHandler : MonoBehaviour
{
    [Header("Prefab de Bloque para la Pieza")]
    [SerializeField] private SpriteRenderer blockVisualPrefab;

    [Header("Configuración de Arrastre")]
    [SerializeField] private float verticalOffsetMobile = 1.5f;
    [SerializeField] private float dragScaleMultiplier = 1.15f;
    [SerializeField] private float animationDuration = 0.2f;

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
        // Guardamos la posición original fija del slot en la escena
        startWorldPos = transform.position;
    }

    public void Setup(BlockShapeData shape)
    {
        CurrentShape = shape;

        // Nos aseguramos de devolver el slot a su base fija
        transform.DOKill();
        transform.position = startWorldPos;
        transform.localScale = Vector3.one;

        // 1. Limpiar bloques anteriores
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }

        if (shape == null) return;

        // 2. Construir bloques según los offsets locales
        var offsets = shape.LocalOffsets;
        for (int i = 0; i < offsets.Count; i++)
        {
            SpriteRenderer block = Instantiate(blockVisualPrefab, transform);
            block.transform.localPosition = new Vector3(offsets[i].x, offsets[i].y, 0f);
            if (shape.cellSprite != null) block.sprite = shape.cellSprite;
            block.color = shape.shapeColor;
        }
    }

    void Update()
    {
        if (Pointer.current == null || CurrentShape == null) return;

        if (Pointer.current.press.wasPressedThisFrame && IsPointerOverShape())
        {
            BeginDrag();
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

    bool IsPointerOverShape()
    {
        Vector2 ptrPos = Pointer.current.position.ReadValue();
        Vector3 worldPos = mainCam.ScreenToWorldPoint(new Vector3(ptrPos.x, ptrPos.y, -mainCam.transform.position.z));
        return Vector2.Distance(new Vector2(transform.position.x, transform.position.y), new Vector2(worldPos.x, worldPos.y)) < 1.2f;
    }

    void BeginDrag()
    {
        isDragging = true;
        OnDragStarted?.Invoke(this);

        transform.DOKill();
        transform.DOScale(Vector3.one * dragScaleMultiplier, animationDuration).SetEase(Ease.OutBack);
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
        transform.DOKill();
        transform.DOScale(Vector3.one, animationDuration).SetEase(Ease.OutQuad);
        OnDragEnded?.Invoke(this, transform.position);
    }

    public void ReturnToStart()
    {
        transform.DOKill();
        transform.DOMove(startWorldPos, animationDuration).SetEase(Ease.OutCubic);
    }
}