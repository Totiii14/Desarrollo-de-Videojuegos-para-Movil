using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;

using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

public class RoomCarouselController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform cameraToMove;

    [Header("Habitaciones (un Transform vacío por habitación, en orden)")]
    [SerializeField] private Transform[] roomCameraPoints;

    [Header("Umbrales")]
    [SerializeField] private float swipeFractionToChangeRoom = 0.25f;
    [SerializeField] private float flickSpeedThreshold = 1200f;
    [SerializeField] private float flickMinDistance = 30f;
    [SerializeField] private float snapDuration = 0.4f;

    private enum DragSource { None, Touch, Mouse }

    private Vector2 startPointerPosition;
    private float dragStartTime;
    private bool isDragging;
    private DragSource activeDragSource = DragSource.None;

    private int currentRoom;
    private Coroutine snapCoroutine;

    public int CurrentRoom => currentRoom;
    public int RoomCount => roomCameraPoints.Length;

    public event Action<int> OnRoomChanged;

    private void Awake()
    {
        if (cameraToMove == null)
            cameraToMove = Camera.main != null ? Camera.main.transform : transform;
    }

    private void Start()
    {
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




    [Header("Bloqueo de Navegación")]
    [SerializeField] private bool isLocked;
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



    // Celular (EnhancedTouch)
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

    // PC: mouse (arrastrar con click)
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

    private void OnDragCanceled(DragSource source)
    {
        if (!isDragging || source != activeDragSource) return;

        isDragging = false;
        activeDragSource = DragSource.None;
        GoToRoom(currentRoom);
    }

    public void GoToRoom(int index) => GoToRoom(index, immediate: false);

    public void GoToRoom(int index, bool immediate)
    {
        currentRoom = WrapIndex(index);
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

    private int WrapIndex(int index)
    {
        if (RoomCount <= 0) return 0;
        return ((index % RoomCount) + RoomCount) % RoomCount;
    }

    private void SetCameraTo(Transform point)
    {
        cameraToMove.SetPositionAndRotation(point.position, point.rotation);
    }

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




    // Inicia el juego en la habitacion -- Eliminar isSleeping = false en SetSpecies de Creature

    //public void SnapToRoom(int roomIndex)
    //{
    //    currentRoom = WrapIndex(roomIndex);
    //    SetCameraTo(roomCameraPoints[currentRoom]);
    //    OnRoomChanged?.Invoke(currentRoom);
    //}


}