using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Fila horizontal de comida en el mundo (sin Canvas). Cumple dos roles
/// deliberadamente unidos en un solo componente:
///
/// 1) LAYOUT: posiciona los slots (pre-instanciados una única vez, nunca
///    destruidos/reinstanciados) mediante matemática de índice + offset.
///
/// 2) ÁRBITRO DE GESTOS: es el único componente que hace polling de
///    Pointer.current. Decide, por umbral, si el gesto activo es "scroll
///    horizontal del carrusel" o "despegue de un alimento hacia la
///    criatura", y en el segundo caso delega el control del transform al
///    DraggableFoodActor correspondiente (BeginLift/UpdateLift/EndLift).
///
/// Por qué está centralizado acá en vez de que cada DraggableFoodActor
/// escuche su propio Pointer.current (como sí hace ShapeDragHandler en
/// Block Blast): con N slots compitiendo por el mismo puntero, dos fuentes
/// de verdad leyendo el mismo gesto para decidir cosas DISTINTAS (uno "yo
/// quiero scrollear", otro "yo quiero despegarme") es una carrera de
/// condición clásica. Con un único árbitro, la decisión es determinista y
/// no depende del orden de ejecución de Update() entre componentes.
/// </summary>
public class FoodCarouselController : MonoBehaviour
{
    enum GestureState { Idle, Undecided, Scrolling, Lifting }

    [Header("Dependencias")]
    [SerializeField] private FoodInventoryManager inventoryManager;
    [SerializeField] private CreatureFeedingReceiver feedingReceiver;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private Transform scrollRoot;
    [SerializeField] private DraggableFoodActor slotPrefab;

    [Header("Layout")]
    [SerializeField] private float slotSpacing = 1.5f;
    [SerializeField] private float carouselPlaneZ;
    [SerializeField] private float visibleWorldWidth = 4f;
    [SerializeField] private bool loopScroll = false;

    [Header("Umbrales de gesto (en unidades de mundo)")]
    [SerializeField] private LayerMask foodSlotLayerMask;
    [SerializeField] private float scrollActivationThreshold = 0.12f;
    [SerializeField] private float liftActivationThreshold = 0.25f;

    [Header("Alimentación")]
    [Tooltip("Plano Z de mundo que sigue la comida una vez despegada del carrusel.")]
    [SerializeField] private float creaturePlaneZ;

    readonly Dictionary<Collider2D, DraggableFoodActor> colliderLookup = new Dictionary<Collider2D, DraggableFoodActor>(16);

    DraggableFoodActor[] slots;
    GestureState gestureState;
    DraggableFoodActor candidateActor;
    Vector3 pointerDownWorldPos;
    float scrollOffset;
    float scrollDragAnchorOffset;
    float scrollDragAnchorX;

    void Awake()
    {
        BuildSlots();
        RepositionAllSlots();
    }

    void OnEnable()
    {
        if (inventoryManager != null) inventoryManager.OnInventoryChanged += HandleInventoryChanged;
    }

    void OnDisable()
    {
        if (inventoryManager != null) inventoryManager.OnInventoryChanged -= HandleInventoryChanged;
    }






    // -----------------------------------------------------------------
    // Construcción de slots (única vez, sin reinstanciar jamás después)
    // -----------------------------------------------------------------

    void BuildSlots()
    {
        IReadOnlyList<FoodType> foods = inventoryManager.KnownFoodTypes;
        slots = new DraggableFoodActor[foods.Count];
        colliderLookup.Clear();

        for (int i = 0; i < foods.Count; i++)
        {
            DraggableFoodActor actor = Instantiate(slotPrefab, scrollRoot);
            actor.Bind(foods[i], feedingReceiver);
            slots[i] = actor;

            if (actor.HitCollider != null)
                colliderLookup[actor.HitCollider] = actor;

            actor.Refresh(inventoryManager.GetCount(foods[i]));
        }
    }

    void HandleInventoryChanged()
    {
        for (int i = 0; i < slots.Length; i++)
            slots[i].Refresh(inventoryManager.GetCount(slots[i].Food));
    }






    // -----------------------------------------------------------------
    // Layout procedural (Zero-GC): sólo matemática de índice + offset
    // -----------------------------------------------------------------

    void ApplyScrollOffset(float rawOffset)
    {
        if (loopScroll)
        {
            float totalWidth = slots.Length * slotSpacing;
            scrollOffset = totalWidth > 0f ? Mathf.Repeat(rawOffset, totalWidth) : 0f;
        }
        else
        {
            scrollOffset = Mathf.Clamp(rawOffset, 0f, MaxScrollOffset());
        }

        RepositionAllSlots();
    }

    float MaxScrollOffset()
    {
        float totalWidth = Mathf.Max(0, slots.Length - 1) * slotSpacing;
        return Mathf.Max(0f, totalWidth - visibleWorldWidth);
    }

    void RepositionAllSlots()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            float localX = i * slotSpacing - scrollOffset;

            if (loopScroll)
            {
                float totalWidth = slots.Length * slotSpacing;
                if (totalWidth > 0f)
                    localX = Mathf.Repeat(localX + visibleWorldWidth * 0.5f, totalWidth) - visibleWorldWidth * 0.5f;
            }

            slots[i].SetSlotLocalPosition(new Vector3(localX, 0f, 0f));
        }
    }





    // -----------------------------------------------------------------
    // Árbitro de gestos (único punto de polling de Pointer.current)
    // -----------------------------------------------------------------

    void Update()
    {
        Pointer pointer = Pointer.current;
        if (pointer == null) return;

        if (pointer.press.wasPressedThisFrame)
        {
            HandlePointerDown(pointer);
        }
        else if (gestureState != GestureState.Idle && pointer.press.isPressed)
        {
            HandlePointerDrag(pointer);
        }
        else if (gestureState != GestureState.Idle && pointer.press.wasReleasedThisFrame)
        {
            HandlePointerUp(pointer);
        }
    }

    void HandlePointerDown(Pointer pointer)
    {
        Vector3 worldPos = ScreenToWorldPlane(pointer.position.ReadValue(), carouselPlaneZ);
        pointerDownWorldPos = worldPos;

        Collider2D hit = Physics2D.OverlapPoint(worldPos, foodSlotLayerMask);
        candidateActor = (hit != null && colliderLookup.TryGetValue(hit, out var actor)) ? actor : null;

        gestureState = GestureState.Undecided;
        scrollDragAnchorOffset = scrollOffset;
        scrollDragAnchorX = worldPos.x;
    }

    void HandlePointerDrag(Pointer pointer)
    {
        switch (gestureState)
        {
            case GestureState.Undecided:
                EvaluateUndecidedGesture(pointer);
                break;

            case GestureState.Scrolling:
                {
                    Vector3 worldPos = ScreenToWorldPlane(pointer.position.ReadValue(), carouselPlaneZ);
                    float rawOffset = scrollDragAnchorOffset - (worldPos.x - scrollDragAnchorX);
                    ApplyScrollOffset(rawOffset);
                    break;
                }

            case GestureState.Lifting:
                {
                    Vector3 worldPos = ScreenToWorldPlane(pointer.position.ReadValue(), creaturePlaneZ);
                    candidateActor.UpdateLift(worldPos);
                    break;
                }
        }
    }

    void EvaluateUndecidedGesture(Pointer pointer)
    {
        Vector3 worldPosCarouselPlane = ScreenToWorldPlane(pointer.position.ReadValue(), carouselPlaneZ);
        Vector3 delta = worldPosCarouselPlane - pointerDownWorldPos;

        bool canLift = candidateActor != null && candidateActor.HasStock;

        if (canLift && delta.y >= liftActivationThreshold && delta.y > Mathf.Abs(delta.x))
        {
            gestureState = GestureState.Lifting;
            Vector3 worldPosCreaturePlane = ScreenToWorldPlane(pointer.position.ReadValue(), creaturePlaneZ);
            candidateActor.BeginLift(worldPosCreaturePlane);
        }
        else if (Mathf.Abs(delta.x) >= scrollActivationThreshold)
        {
            gestureState = GestureState.Scrolling;
        }
    }

    void HandlePointerUp(Pointer pointer)
    {
        if (gestureState == GestureState.Lifting && candidateActor != null)
        {
            candidateActor.EndLift();
        }

        gestureState = GestureState.Idle;
        candidateActor = null;
    }

    private Vector3 ScreenToWorldPlane(Vector2 screenPos, float planeZ)
    {
        Ray ray = worldCamera.ScreenPointToRay(screenPos);
        Plane targetPlane = new Plane(Vector3.forward, new Vector3(0f, 0f, planeZ));

        if (targetPlane.Raycast(ray, out float enterDistance))
        {
            return ray.GetPoint(enterDistance);
        }

        return new Vector3(ray.origin.x, ray.origin.y, planeZ);
    }
}