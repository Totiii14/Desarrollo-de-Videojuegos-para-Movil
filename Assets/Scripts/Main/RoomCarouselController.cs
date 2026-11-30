using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;

using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

// Navegación entre habitaciones deslizando el dedo de costado.
// La cámara sigue al dedo y al soltar se acomoda en la habitación que corresponda.
// El carrusel es infinito: las habitaciones se van reacomodando para que de la última
// se pase a la primera con un solo deslizamiento. Avisa cada cambio con OnRoomChanged.
public class RoomCarouselController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform cameraToMove;

    [Header("Habitaciones")]
    [Tooltip("Transform vacío por habitación, en orden")]
    [SerializeField] private Transform[] roomCameraPoints;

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

    // Quién empezó el gesto, para que mouse y touch no se mezclen
    private enum DragSource { None, Touch, Mouse }

    private Vector2 startPointerPosition;
    private float dragStartTime;
    private DragSource activeDragSource = DragSource.None;
    private bool IsDragging => activeDragSource != DragSource.None;

    private int currentRoom;
    private Coroutine snapCoroutine;

    // Carrusel infinito: distancia entre habitaciones y qué objetos pertenecen a cada una
    private Vector3 roomSpacing;
    private List<Transform>[] roomContent;

    public int CurrentRoom => currentRoom;
    private int RoomCount => roomCameraPoints.Length;

    // Se dispara cada vez que se llega a una habitación nueva (manda el índice)
    public event Action<int> OnRoomChanged;

    // Bloquea la navegación (por ejemplo, mientras la mascota duerme).
    // Si se bloquea en medio de un deslizamiento, la cámara vuelve a su habitación.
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

    // Va en Start y no en Awake para que la mascota ya esté colgada de la cámara
    // y no se detecte como parte de una habitación
    private void Start()
    {
        BuildRoomContent();
        GoToRoom(currentRoom, immediate: true);
    }

    private void OnEnable() => EnhancedTouchSupport.Enable();
    private void OnDisable() => EnhancedTouchSupport.Disable();

    // ---------- Input ----------

    // Pasa el primer dedo (o el mouse, para el editor) a la misma lógica de arrastre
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

    // Empieza a arrastrar, salvo que esté bloqueado, haya un panel abierto,
    // o el dedo esté sobre la UI o sobre la mascota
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

    // Al soltar decide si cambia de habitación: por distancia arrastrada o por velocidad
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

    // Gesto interrumpido: vuelve a la habitación donde estaba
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

    // Índice circular: con 3 habitaciones, -1 pasa a 2 y 3 pasa a 0
    private int WrapIndex(int index)
    {
        if (RoomCount <= 0) return 0;
        return ((index % RoomCount) + RoomCount) % RoomCount;
    }

    // ---------- Carrusel infinito ----------

    // Arma la lista de objetos de cada habitación (una sola vez, en Start).
    // Necesita al menos 3 habitaciones a la misma distancia entre sí; si no, el carrusel no da la vuelta.
    private void BuildRoomContent()
    {
        roomContent = null;
        if (RoomCount < 3) return;

        roomSpacing = roomCameraPoints[1].position - roomCameraPoints[0].position;
        if (roomSpacing.sqrMagnitude < 0.0001f) return;

        roomContent = new List<Transform>[RoomCount];
        for (int i = 0; i < RoomCount; i++) roomContent[i] = new List<Transform>();

        AutoDetectRoomContent();
    }

    // Busca renderers, luces y colliders de la escena y los asigna a la habitación más cercana.
    // Sube por la jerarquía mientras el padre tenga solo cosas de esa misma habitación,
    // así se mueven objetos completos y no pedacitos sueltos.
    private void AutoDetectRoomContent()
    {
        Vector3 axis = roomSpacing.normalized;
        float halfWidth = roomSpacing.magnitude * 0.5f;

        List<Component> spatial = new List<Component>();
        spatial.AddRange(FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        spatial.AddRange(FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        spatial.AddRange(FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        spatial.AddRange(FindObjectsByType<Collider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None));

        Dictionary<Transform, int> hierarchyRoomCache = new Dictionary<Transform, int>();
        Dictionary<Transform, int> picked = new Dictionary<Transform, int>();

        foreach (Component c in spatial)
        {
            if (c == null || IsExcluded(c.transform)) continue;
            if (c is Light light && light.type == LightType.Directional) continue;

            int room = RoomAt(CenterOf(c), axis, halfWidth);
            if (room < 0) continue;

            Transform t = c.transform;
            while (t.parent != null && !IsExcluded(t.parent) && HierarchyRoom(t.parent, axis, halfWidth, hierarchyRoomCache) == room)
                t = t.parent;

            picked[t] = room;
        }

        // Se queda solo con los de más arriba: si ya se mueve el padre, el hijo viene con él
        foreach (KeyValuePair<Transform, int> kv in picked)
        {
            bool ancestorPicked = false;
            for (Transform p = kv.Key.parent; p != null; p = p.parent)
                if (picked.ContainsKey(p)) { ancestorPicked = true; break; }

            if (ancestorPicked) continue;

            roomContent[kv.Value].Add(kv.Key);

            foreach (Renderer r in kv.Key.GetComponentsInChildren<Renderer>(true))
                if (r.isPartOfStaticBatch)
                    Debug.LogWarning($"[RoomCarousel] '{r.name}' está marcado como Static y no se va a ver moverse. Destildá 'Static' en el Inspector.", r);
        }
    }

    // La habitación de todo lo que hay debajo de t: -1 si no hay nada espacial,
    // -2 si mezcla habitaciones o contiene algo que no se debe mover
    private int HierarchyRoom(Transform t, Vector3 axis, float halfWidth, Dictionary<Transform, int> cache)
    {
        if (cache.TryGetValue(t, out int cached)) return cached;

        int result = -1;
        foreach (Component c in t.GetComponentsInChildren<Component>(true))
        {
            if (!(c is Renderer || c is Light || c is Collider || c is Collider2D || c is Camera)) continue;
            if (c is Camera || IsExcluded(c.transform)) { result = -2; break; }
            if (c is Light light && light.type == LightType.Directional) { result = -2; break; }

            int room = RoomAt(CenterOf(c), axis, halfWidth);
            if (room < 0 || (result >= 0 && room != result)) { result = -2; break; }
            result = room;
        }

        cache[t] = result;
        return result;
    }

    // Centro real del objeto (por sus bounds), más confiable que el pivot
    private static Vector3 CenterOf(Component c)
    {
        switch (c)
        {
            case Renderer r: return r.bounds.center;
            case Collider col: return col.bounds.center;
            case Collider2D col2: return col2.bounds.center;
            default: return c.transform.position;
        }
    }

    // Habitación más cercana medida sobre el eje de las habitaciones (-1 si ninguna está a menos de media habitación)
    private int RoomAt(Vector3 worldPos, Vector3 axis, float halfWidth)
    {
        int best = -1;
        float bestDist = halfWidth;
        for (int i = 0; i < RoomCount; i++)
        {
            float d = Mathf.Abs(Vector3.Dot(worldPos - roomCameraPoints[i].position, axis));
            if (d < bestDist) { bestDist = d; best = i; }
        }
        return best;
    }

    // Cosas que nunca se mueven con las habitaciones: UI, cámara, mascota, comida y los puntos de cámara
    private bool IsExcluded(Transform t)
    {
        if (t is RectTransform) return true;
        if (t.IsChildOf(cameraToMove) || t.IsChildOf(transform)) return true;
        if (t.GetComponentInParent<Creature>(true) != null) return true;
        if (t.GetComponentInParent<DraggableFoodActor>(true) != null) return true;
        if (t.GetComponentInParent<Camera>(true) != null) return true;

        foreach (Transform point in roomCameraPoints)
            if (point != null && point.IsChildOf(t)) return true;

        return false;
    }

    // Mueve las habitaciones para que las vecinas de la actual queden pegadas a izquierda y derecha.
    // Así ir de la última a la primera es un paso más y no un viaje por encima de las del medio.
    private void ArrangeRoomsAround(int center)
    {
        if (roomContent == null) return;

        Vector3 centerPos = roomCameraPoints[center].position;
        int rightCount = RoomCount / 2;
        int leftCount = RoomCount - 1 - rightCount;

        for (int k = 1; k <= rightCount; k++)
            PlaceRoom(WrapIndex(center + k), centerPos + roomSpacing * k);

        for (int k = 1; k <= leftCount; k++)
            PlaceRoom(WrapIndex(center - k), centerPos - roomSpacing * k);
    }

    // Traslada una habitación entera (su contenido y su punto de cámara) a la posición pedida
    private void PlaceRoom(int room, Vector3 targetCameraPointPos)
    {
        Transform point = roomCameraPoints[room];

        Vector3 delta = targetCameraPointPos - point.position;
        if (delta.sqrMagnitude < 0.0001f) return;

        bool pointMoved = false;
        foreach (Transform t in roomContent[room])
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

    // Lleva la cámara al punto con una curva suave en snapDuration segundos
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
