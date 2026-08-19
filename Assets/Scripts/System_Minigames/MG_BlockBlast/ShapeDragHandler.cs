using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;

public class ShapeDragHandler : MonoBehaviour
{
    private static ShapeDragHandler activeDragger = null;

    [Header("Prefab de Bloque para la Pieza")]
    [SerializeField] private GameObject blockVisualPrefab;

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

    private readonly List<GameObject> activeBlockVisuals = new List<GameObject>(5);
    private Vector3 startWorldPos;
    private bool isDragging;
    private Camera cachedCam;

    private Camera ActiveCam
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
        startWorldPos = transform.position;
    }

    public void Setup(BlockShapeData shape)
    {
        CurrentShape = shape;
        transform.DOKill();
        transform.position = startWorldPos;
        transform.localScale = restScale;

        // 1. Despawn limpio hacia el pool
        ClearCurrentVisuals();

        if (shape == null || blockVisualPrefab == null) return;

        // 2. Spawn y posicionamiento con escala normalizada
        var offsets = shape.LocalOffsets;
        for (int i = 0; i < offsets.Count; i++)
        {
            Vector3 localPos = new Vector3(
                offsets[i].x * blockSpacing,
                offsets[i].y * blockSpacing,
                0f);

            GameObject blockObj;
            if (PoolManager.Instance != null)
            {
                blockObj = PoolManager.Instance.Spawn(blockVisualPrefab, transform.position + localPos, Quaternion.identity, transform);
            }
            else
            {
                blockObj = Instantiate(blockVisualPrefab, transform);
            }

            // Restauramos transform local exacto
            blockObj.transform.localPosition = localPos;
            blockObj.transform.localRotation = Quaternion.identity;
            blockObj.transform.localScale = blockVisualPrefab.transform.localScale; // Conserva la escala original del prefab

            if (blockObj.TryGetComponent<SpriteRenderer>(out var sr))
            {
                if (shape.cellSprite != null)
                {
                    sr.sprite = shape.cellSprite;
                    if (shape.cellMaterial != null) sr.material = shape.cellMaterial;
                }
                sr.color = shape.shapeColor;
            }

            activeBlockVisuals.Add(blockObj);
        }
    }

    public void ClearCurrentVisuals()
    {
        for (int i = 0; i < activeBlockVisuals.Count; i++)
        {
            if (activeBlockVisuals[i] == null) continue;

            activeBlockVisuals[i].transform.DOKill(); // Matamos cualquier tween residual

            if (PoolManager.Instance != null)
                PoolManager.Instance.Despawn(activeBlockVisuals[i]);
            else
                Destroy(activeBlockVisuals[i]);
        }
        activeBlockVisuals.Clear();
    }

    void Update()
    {
        if (Pointer.current == null || CurrentShape == null) return;

        if (activeDragger != null && activeDragger != this) return;

        if (Pointer.current.press.wasPressedThisFrame && activeDragger == null)
        {
            Vector2 touch2D = GetPointerWorldPosition();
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
        float myRadius = CurrentShape.HitRadius * transform.localScale.x;

        if (myDist > myRadius) return false;

        var allHandlers = transform.parent != null
            ? transform.parent.GetComponentsInChildren<ShapeDragHandler>()
            : FindObjectsByType<ShapeDragHandler>(FindObjectsSortMode.None);

        for (int i = 0; i < allHandlers.Length; i++)
        {
            ShapeDragHandler other = allHandlers[i];
            if (other == this || other.CurrentShape == null || !other.gameObject.activeInHierarchy) continue;

            float otherDist = Vector2.Distance((Vector2)other.transform.position, touchPos);
            float otherRadius = other.CurrentShape.HitRadius * other.transform.localScale.x;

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
        Vector2 touchWorld = GetPointerWorldPosition();
        Vector3 newPos = new Vector3(touchWorld.x, touchWorld.y + verticalOffsetMobile, 0f);
        transform.position = newPos;

        OnDragUpdated?.Invoke(this, newPos);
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
        transform.localScale = restScale;
    }

    void OnDestroy()
    {
        if (activeDragger == this) activeDragger = null;
        ClearCurrentVisuals();
        OnDragStarted = null;
        OnDragUpdated = null;
        OnDragEnded = null;
        transform.DOKill();
    }
}