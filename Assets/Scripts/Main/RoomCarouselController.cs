using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;

using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

// Navegación entre habitaciones infinita
public class RoomCarouselController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform cameraToMove;

    [Header("Habitaciones")]
    [Tooltip("Transform vacío por habitación, en orden")]
    [SerializeField] private Transform[] roomCameraPoints;
    [Tooltip("Lo que se mueve con cada habitación, en el mismo orden que Room Camera Points")]
    [SerializeField] private RoomContent[] roomContents;

    [Serializable]
    public class RoomContent
    {
        public Transform[] objects;
    }

    [Header("Umbrales")]
    [Tooltip("Qué fracción de la pantalla hay que arrastrar para cambiar de habitación")]
    [SerializeField] private float swipeFractionToChangeRoom = 0.25f;
    [Tooltip("Velocidad mínima (px/seg) para que un deslizamiento rápido cuente como cambio")]
    [SerializeField] private float flickSpeedThreshold = 1200f;
    [Tooltip("Distancia mínima (px) para que un deslizamiento rápido cuente")]
    [SerializeField] private float flickMinDistance = 30f;
    [SerializeField] private float snapDuration = 0.4f;

    [Header("Bloqueo de Navegación")]
    [SerializeField] private bool isLocked;

    private enum DragSource { None, Touch, Mouse }

    private Vector2 startPointerPosition;
    private float dragStartTime;
    private DragSource activeDragSource = DragSource.None;
    private bool IsDragging => activeDragSource != DragSource.None;

    private int currentRoom;
    private Coroutine snapCoroutine;

    private Vector3 roomSpacing;
    private bool canWrap;

    public int CurrentRoom => currentRoom;
    private int RoomCount => roomCameraPoints.Length;

    // Cada vez que se llega a una habitación nueva (manda el índice)
    public event Action<int> OnRoomChanged;

    public bool IsLocked
    {
        get => isLocked;
        set
        {
            if (isLocked == value) return;
            isLocked = value;
            if (isLocked) CancelDrag();
        }
    }

    private void Awake()
    {
        if (cameraToMove == null)
            cameraToMove = Camera.main != null ? Camera.main.transform : transform;
    }

    private void Start()
    {
        SetupInfiniteCarousel();
        GoToRoom(currentRoom, immediate: true);
    }

    private void OnEnable() => EnhancedTouchSupport.Enable();
    private void OnDisable() => EnhancedTouchSupport.Disable();

    // ---------- Input ----------

    // Pasa el primer dedo a la misma lógica de arrastre
    private void Update()
    {
        if (Touch.activeTouches.Count > 0)
        {
            Touch touch = Touch.activeTouches[0];
            switch (touch.phase)
            {
                case TouchPhase.Began: BeginDrag(DragSource.Touch, touch.screenPosition); break;
                case TouchPhase.Moved: MoveDrag(DragSource.Touch, touch.screenPosition); break;
                case TouchPhase.Ended: EndDrag(DragSource.Touch, touch.screenPosition); break;
                case TouchPhase.Canceled: CancelDrag(); break;
            }
        }
        else if (activeDragSource == DragSource.Touch)
        {
            CancelDrag();
        }

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 mousePos = mouse.position.ReadValue();
        if (mouse.leftButton.wasPressedThisFrame) BeginDrag(DragSource.Mouse, mousePos);
        else if (mouse.leftButton.wasReleasedThisFrame) EndDrag(DragSource.Mouse, mousePos);
        else if (mouse.leftButton.isPressed) MoveDrag(DragSource.Mouse, mousePos);
    }

    // ---------- Arrastre ----------

    // Empieza salvo que esté bloqueado, haya un panel abierto o el dedo esté sobre la UI o mascota
    private void BeginDrag(DragSource source, Vector2 screenPosition)
    {
        if (isLocked || IsDragging || UIManager.IsUIBlocking) return;
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return;
        if (CreatureTouchHandler.IsPointerOverCreature(screenPosition)) return;

        StopSnap();
        activeDragSource = source;
        startPointerPosition = screenPosition;
        dragStartTime = Time.time;
    }

    // La cámara sigue al dedo entre la habitación actual y la vecina
    private void MoveDrag(DragSource source, Vector2 screenPosition)
    {
        if (source != activeDragSource) return;

        float fraction = Mathf.Clamp(-(screenPosition.x - startPointerPosition.x) / Screen.width, -1f, 1f);
        if (fraction == 0f)
        {
            SetCameraTo(roomCameraPoints[currentRoom]);
            return;
        }

        Transform from = roomCameraPoints[currentRoom];
        Transform to = roomCameraPoints[WrapIndex(currentRoom + (int)Mathf.Sign(fraction))];
        float t = Mathf.Abs(fraction);
        cameraToMove.SetPositionAndRotation(Vector3.Lerp(from.position, to.position, t), Quaternion.Slerp(from.rotation, to.rotation, t));
    }

    // Al soltar decide si cambia de habitación por distancia o velocidad
    private void EndDrag(DragSource source, Vector2 screenPosition)
    {
        if (source != activeDragSource) return;
        activeDragSource = DragSource.None;

        float deltaX = screenPosition.x - startPointerPosition.x;
        float fraction = -deltaX / Screen.width;
        float speed = Mathf.Abs(deltaX) / Mathf.Max(Time.time - dragStartTime, 0.0001f);

        bool crossedDistance = Mathf.Abs(fraction) >= swipeFractionToChangeRoom;
        bool wasFlick = Mathf.Abs(deltaX) >= flickMinDistance && speed >= flickSpeedThreshold;

        GoToRoom(crossedDistance || wasFlick ? currentRoom + (int)Mathf.Sign(fraction) : currentRoom);
    }

    private void CancelDrag()
    {
        if (!IsDragging) return;
        activeDragSource = DragSource.None;
        GoToRoom(currentRoom);
    }

    // ---------- Navegación ----------

    // Acomoda las vecinas, lleva la cámara a la habitación y avisa con OnRoomChanged
    private void GoToRoom(int index, bool immediate = false)
    {
        currentRoom = WrapIndex(index);
        ArrangeRoomsAround(currentRoom);
        Transform target = roomCameraPoints[currentRoom];

        StopSnap();
        if (immediate) SetCameraTo(target);
        else snapCoroutine = StartCoroutine(SnapRoutine(target));

        OnRoomChanged?.Invoke(currentRoom);
    }

    // Índice circular (-1 pasa a 2 y 3 pasa a 0)
    private int WrapIndex(int index)
    {
        if (RoomCount <= 0) return 0;
        return ((index % RoomCount) + RoomCount) % RoomCount;
    }

    // ---------- Carrusel infinito ----------

    private void SetupInfiniteCarousel()
    {
        canWrap = false;
        if (RoomCount < 3) return;

        if (roomContents == null || roomContents.Length != RoomCount)
        {
            Debug.LogWarning($"[RoomCarousel] Room Contents tiene que tener {RoomCount} elementos, uno por habitación.", this);
            return;
        }

        roomSpacing = roomCameraPoints[1].position - roomCameraPoints[0].position;
        if (roomSpacing.sqrMagnitude < 0.0001f) return;

        canWrap = true;

        foreach (RoomContent room in roomContents)
            foreach (Transform t in room.objects)
                if (t != null && t.gameObject.isStatic)
                    Debug.LogWarning($"[RoomCarousel] '{t.name}' está marcado como Static y no se va a mover. Destildá 'Static'.", t);
    }

    // Mueve las habitaciones para que las vecinas de la actual queden pegadas a izquierda y derecha.
    private void ArrangeRoomsAround(int center)
    {
        if (!canWrap) return;

        Vector3 centerPos = roomCameraPoints[center].position;
        int rightCount = RoomCount / 2;
        int leftCount = RoomCount - 1 - rightCount;

        for (int k = 1; k <= rightCount; k++)
            PlaceRoom(WrapIndex(center + k), centerPos + roomSpacing * k);

        for (int k = 1; k <= leftCount; k++)
            PlaceRoom(WrapIndex(center - k), centerPos - roomSpacing * k);
    }

    // Traslada una habitación entera a la posición pedida
    private void PlaceRoom(int room, Vector3 targetCameraPointPos)
    {
        Transform point = roomCameraPoints[room];

        Vector3 delta = targetCameraPointPos - point.position;
        if (delta.sqrMagnitude < 0.0001f) return;

        bool pointMoved = false;
        foreach (Transform t in roomContents[room].objects)
        {
            if (t == null) continue;
            t.position += delta;
            if (point.IsChildOf(t)) pointMoved = true;
        }

        if (!pointMoved) point.position += delta;
    }

    // ---------- Cámara ----------

    private void SetCameraTo(Transform point)
    {
        cameraToMove.SetPositionAndRotation(point.position, point.rotation);
    }

    private void StopSnap()
    {
        if (snapCoroutine == null) return;
        StopCoroutine(snapCoroutine);
        snapCoroutine = null;
    }

    // Lleva la cámara al punto
    private IEnumerator SnapRoutine(Transform target)
    {
        cameraToMove.GetPositionAndRotation(out Vector3 startPos, out Quaternion startRot);

        float elapsed = 0f;
        while (elapsed < snapDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / snapDuration);
            cameraToMove.SetPositionAndRotation(Vector3.Lerp(startPos, target.position, t), Quaternion.Slerp(startRot, target.rotation, t));
            yield return null;
        }

        SetCameraTo(target);
        snapCoroutine = null;
    }
}
