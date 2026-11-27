using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;

using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

// Navegación entre habitaciones con swipe horizontal.
// Mueve la cámara de un punto a otro y reacomoda las habitaciones para que el carrusel sea infinito.
// Avisa los cambios con OnRoomChanged (lo escucha RoomUIManager).
public class RoomCarouselController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform cameraToMove;

    [Header("Habitaciones")]
    [Tooltip("Transform vacío por habitación, en orden")]
    [SerializeField] private Transform[] roomCameraPoints;

    [Header("Carrusel infinito")]
    [Tooltip("Opcional. Objeto padre con TODO el contenido de cada habitación, en el mismo orden que roomCameraPoints. " +
             "Si está vacío y 'Auto Detect Room Content' está activo, el contenido se detecta solo por posición.")]
    [SerializeField] private Transform[] roomRoots;
    [Tooltip("Detecta automáticamente qué objetos (renderers, luces, colliders) pertenecen a cada habitación según su posición.")]
    [SerializeField] private bool autoDetectRoomContent = true;
    [Tooltip("Objetos que NUNCA se deben mover con las habitaciones (además de la cámara, la mascota y la UI).")]
    [SerializeField] private Transform[] excludeFromRooms;
    [SerializeField] private bool logDetectedRooms = true;

    [Header("Umbrales")]
    [SerializeField] private float swipeFractionToChangeRoom = 0.25f;
    [SerializeField] private float flickSpeedThreshold = 1200f;
    [SerializeField] private float flickMinDistance = 30f;
    [SerializeField] private float snapDuration = 0.4f;

    [Header("Bloqueo de Navegación")]
    [SerializeField] private bool isLocked;

    // Quién empezó el gesto, para que mouse y touch no se mezclen
    private enum DragSource { None, Touch, Mouse }

    private Vector2 startPointerPosition;
    private float dragStartTime;
    private bool isDragging;
    private DragSource activeDragSource = DragSource.None;

    private int currentRoom;
    private Coroutine snapCoroutine;

    public int CurrentRoom => currentRoom;
    public int RoomCount => roomCameraPoints.Length;

    // Se dispara cada vez que se llega a una habitación nueva (índice)
    public event Action<int> OnRoomChanged;

    private void Awake()
    {
        if (cameraToMove == null)
            cameraToMove = Camera.main != null ? Camera.main.transform : transform;
    }

    private void Start()
    {
        // Esto va en Start y no en Awake asi la mascota ya se colgó de la cámara y no se detecta como parte de una habitación
        BuildRoomContent();
        GoToRoom(currentRoom, immediate: true);
    }

    private void OnEnable()
    {
        EnhancedTouchSupport.Enable();
    }

    private void OnDisable()
    {
        EnhancedTouchSupport.Disable();
    }

    private void Update()
    {
        HandleTouch();
        HandleMouse();
    }

    // Bloquea la navegación
    // Si se bloquea en medio de un swipe, la cámara vuelve a su habitación.
    public bool IsLocked
    {
        get => isLocked;
        set
        {
            if (isLocked == value) return;
            isLocked = value;

            if (isLocked && isDragging)
            {
                OnDragCanceled(activeDragSource);
            }
        }
    }

    // ---------- Input ----------

    // Traduce las fases del primer dedo a los métodos OnDrag
    private void HandleTouch()
    {
        if (Touch.activeTouches.Count == 0)
        {
            if (activeDragSource == DragSource.Touch)
            {
                OnDragCanceled(DragSource.Touch);
            }
            return;
        }

        Touch touch = Touch.activeTouches[0];

        switch (touch.phase)
        {
            case TouchPhase.Began:
                OnDragBegan(DragSource.Touch, touch.screenPosition);
                break;

            case TouchPhase.Moved:
                OnDragMoved(DragSource.Touch, touch.screenPosition);
                break;

            case TouchPhase.Ended:
                OnDragEnded(DragSource.Touch, touch.screenPosition);
                break;

            case TouchPhase.Canceled:
                OnDragCanceled(DragSource.Touch);
                break;
        }
    }

    // Lo mismo para el mouse, así se puede probar en el Editor
    private void HandleMouse()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        if (mouse.leftButton.wasPressedThisFrame)
            OnDragBegan(DragSource.Mouse, mouse.position.ReadValue());
        else if (mouse.leftButton.wasReleasedThisFrame)
            OnDragEnded(DragSource.Mouse, mouse.position.ReadValue());
        else if (mouse.leftButton.isPressed)
            OnDragMoved(DragSource.Mouse, mouse.position.ReadValue());
    }

    // ---------- Swipe ----------

    // Empieza el swipe si pasa estos filtros: sin tocar UI o mascota, tener un panel abierto, o isLocked
    private void OnDragBegan(DragSource source, Vector2 screenPosition)
    {
        if (isLocked) return;
        if (activeDragSource != DragSource.None) return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return;
        }

        if (CreatureTouchHandler.IsPointerOverCreature(screenPosition)) return;

        if (UIManager.IsUIBlocking) return;

        if (snapCoroutine != null)
        {
            StopCoroutine(snapCoroutine);
            snapCoroutine = null;
        }

        activeDragSource = source;
        startPointerPosition = screenPosition;
        dragStartTime = Time.time;
        isDragging = true;
    }

    // La cámara sigue al dedo en vivo entre la habitación actual y la vecina
    private void OnDragMoved(DragSource source, Vector2 screenPosition)
    {
        if (!isDragging || source != activeDragSource) return;

        float deltaX = screenPosition.x - startPointerPosition.x;
        float fraction = Mathf.Clamp(-deltaX / Screen.width, -1f, 1f);

        if (fraction == 0f)
        {
            SetCameraTo(roomCameraPoints[currentRoom]);
            return;
        }

        int neighbor = WrapIndex(currentRoom + (int)Mathf.Sign(fraction));

        Transform from = roomCameraPoints[currentRoom];
        Transform to = roomCameraPoints[neighbor];
        float t = Mathf.Abs(fraction);

        cameraToMove.SetPositionAndRotation(Vector3.Lerp(from.position, to.position, t), Quaternion.Slerp(from.rotation, to.rotation, t));
    }

    // Al soltar decide si cambia de habitación: por distancia (25% de pantalla) o por velocidad (flick)
    private void OnDragEnded(DragSource source, Vector2 screenPosition)
    {
        if (!isDragging || source != activeDragSource) return;

        isDragging = false;
        activeDragSource = DragSource.None;

        float deltaX = screenPosition.x - startPointerPosition.x;
        float fraction = -deltaX / Screen.width;

        float duration = Mathf.Max(Time.time - dragStartTime, 0.0001f);
        float speed = Mathf.Abs(deltaX) / duration;

        bool crossedDistance = Mathf.Abs(fraction) >= swipeFractionToChangeRoom;
        bool wasFlick = Mathf.Abs(deltaX) >= flickMinDistance && speed >= flickSpeedThreshold;

        int target = currentRoom;
        if (crossedDistance || wasFlick)
            target = currentRoom + (int)Mathf.Sign(fraction);

        GoToRoom(target);
    }

    // Gesto interrumpido: vuelve a la habitación donde estaba
    private void OnDragCanceled(DragSource source)
    {
        if (!isDragging || source != activeDragSource) return;

        isDragging = false;
        activeDragSource = DragSource.None;
        GoToRoom(currentRoom);
    }

    // ---------- Navegación ----------

    public void GoToRoom(int index) => GoToRoom(index, immediate: false);

    // Acomoda las vecinas, mueve la cámara y avisa con OnRoomChanged
    public void GoToRoom(int index, bool immediate)
    {
        currentRoom = WrapIndex(index);
        ArrangeRoomsAround(currentRoom);
        Transform target = roomCameraPoints[currentRoom];

        if (snapCoroutine != null)
        {
            StopCoroutine(snapCoroutine);
            snapCoroutine = null;
        }

        if (immediate)
            SetCameraTo(target);
        else
            snapCoroutine = StartCoroutine(SnapRoutine(target));

        OnRoomChanged?.Invoke(currentRoom);
    }

    // Índice circular: con 3 habitaciones, -1 pasa a 2 y 3 pasa a 0
    private int WrapIndex(int index)
    {
        if (RoomCount <= 0) return 0;
        return ((index % RoomCount) + RoomCount) % RoomCount;
    }

    // ---------- Carrusel infinito ----------

    private Vector3 roomSpacing;
    private bool canWrapSeamlessly;
    private List<Transform>[] roomContent;

    // Arma la lista de objetos de cada habitación (una vez, en Start).
    // Necesita al menos 3 habitaciones y que estén a la misma distancia entre sí.
    private void BuildRoomContent()
    {
        canWrapSeamlessly = false;
        if (RoomCount < 3) return;

        roomSpacing = roomCameraPoints[1].position - roomCameraPoints[0].position;
        if (roomSpacing.sqrMagnitude < 0.0001f) return;

        roomContent = new List<Transform>[RoomCount];
        for (int i = 0; i < RoomCount; i++) roomContent[i] = new List<Transform>();

        bool hasRoots = roomRoots != null && roomRoots.Length == RoomCount;
        if (roomRoots != null && roomRoots.Length > 0 && !hasRoots)
            Debug.LogWarning($"[RoomCarousel] roomRoots tiene {roomRoots.Length} elementos y roomCameraPoints {RoomCount}. Se ignora.", this);

        if (hasRoots)
        {
            for (int i = 0; i < RoomCount; i++)
                if (roomRoots[i] != null) roomContent[i].Add(roomRoots[i]);
        }
        else if (autoDetectRoomContent)
        {
            AutoDetectRoomContent();
        }
        else
        {
            return;
        }

        canWrapSeamlessly = true;

        if (logDetectedRooms)
        {
            StringBuilder sb = new StringBuilder("[RoomCarousel] Contenido por habitación:\n");
            for (int i = 0; i < RoomCount; i++)
            {
                sb.Append("  Habitación ").Append(i).Append(": ");
                foreach (Transform t in roomContent[i]) sb.Append(t.name).Append(", ");
                sb.AppendLine();
            }
            Debug.Log(sb.ToString(), this);
        }
    }

    // Busca renderers, luces y colliders de la escena y los asigna a la habitación más cercana
    // (según su posición a lo largo del eje de las habitaciones). Sube por la jerarquía mientras
    // el padre contenga solo cosas de esa misma habitación, para mover objetos completos.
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

    // Devuelve la habitación de todo lo que hay debajo de t: -1 si no hay nada espacial,
    // -2 si mezcla habitaciones o contiene algo que no se debe mover.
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

    // Centro real del objeto (bounds), más confiable que el pivot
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

    // Cosas que nunca se mueven con las habitaciones: UI, cámara, mascota, comida y la lista del Inspector
    private bool IsExcluded(Transform t)
    {
        if (t is RectTransform) return true;                                  // UI
        if (cameraToMove != null && t.IsChildOf(cameraToMove)) return true;   // cámara y lo que cuelga de ella
        if (t.IsChildOf(transform)) return true;
        if (t.GetComponentInParent<Creature>(true) != null) return true;      // mascota
        if (t.GetComponentInParent<DraggableFoodActor>(true) != null) return true; // comida arrastrable
        if (t.GetComponentInParent<Camera>(true) != null) return true;

        foreach (Transform point in roomCameraPoints)
            if (point != null && point.IsChildOf(t)) return true;             // no mover CameraPositions entero

        if (excludeFromRooms != null)
            foreach (Transform ex in excludeFromRooms)
                if (ex != null && t.IsChildOf(ex)) return true;

        return false;
    }

    /// <summary>
    /// Mueve las habitaciones para que, alrededor de la actual, las vecinas queden pegadas
    /// a izquierda y derecha. Así ir de la última a la primera es un paso más y no un viaje
    /// por encima de las del medio.
    /// </summary>
    private void ArrangeRoomsAround(int center)
    {
        if (!canWrapSeamlessly) return;

        Vector3 centerPos = roomCameraPoints[center].position;
        int rightCount = RoomCount / 2;              // con 3 habitaciones: 1 a la derecha
        int leftCount = RoomCount - 1 - rightCount;  // y 1 a la izquierda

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

    // Lleva la cámara al punto con una curva suave (SmoothStep) en snapDuration segundos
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