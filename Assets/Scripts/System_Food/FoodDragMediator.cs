using UnityEngine;
using UnityEngine.EventSystems;

// Lleva la comida desde la lista hasta la mascota
[DisallowMultipleComponent]
public class FoodDragMediator : MonoBehaviour
{
    [Header("Cámara y Proyección")]
    [SerializeField] private Camera mainCamera;
    [Tooltip("Cuánto más cerca de la cámara que la mascota se dibuja la comida arrastrada")]
    [SerializeField] private float zOffsetTowardsCamera = 0.5f;

    [Header("Receptor")]
    [SerializeField] private CreatureFeedingReceiver feedingReceiver;

    [Header("Proxy Visual")]
    [SerializeField] private SpriteRenderer proxyRenderer;

    private Plane projectionPlane;
    private FoodSlotUI activeSlot;

    private void Awake()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        proxyRenderer.sortingOrder = 100;
        proxyRenderer.gameObject.SetActive(false);
    }

    public void RegisterSlot(FoodSlotUI slot)
    {
        slot.DragDispatcher.OnDragInitiated += HandleDragStarted;
        slot.DragDispatcher.OnDragUpdated += HandleDragUpdated;
        slot.DragDispatcher.OnDragEnded += HandleDragEnded;
    }

    // Empieza a arrastrar si quedan unidades de esa comida
    private void HandleDragStarted(UIDragToWorldDispatcher dispatcher, PointerEventData eventData)
    {
        FoodSlotUI slot = dispatcher.GetComponent<FoodSlotUI>();
        if (!slot.HasStock) return;

        activeSlot = slot;
        UpdateProjectionPlane();

        proxyRenderer.sprite = slot.CurrentFood.icon;
        proxyRenderer.gameObject.SetActive(true);
        MoveProxyTo(eventData.position);
    }

    private void HandleDragUpdated(UIDragToWorldDispatcher dispatcher, PointerEventData eventData)
    {
        if (activeSlot != null) MoveProxyTo(eventData.position);
    }

    // Si cayó sobre la mascota le da la comida
    private void HandleDragEnded(UIDragToWorldDispatcher dispatcher, PointerEventData eventData)
    {
        if (activeSlot == null) return;

        if (feedingReceiver.IsPositionInFeedingZone(proxyRenderer.transform.position))
            feedingReceiver.TryFeed(activeSlot.CurrentFood);

        proxyRenderer.gameObject.SetActive(false);
        activeSlot = null;
    }

    private void UpdateProjectionPlane()
    {
        Vector3 target = feedingReceiver.transform.position;
        Vector3 camToTarget = (target - mainCamera.transform.position).normalized;
        float planeZ = (target - camToTarget * zOffsetTowardsCamera).z;
        projectionPlane = new Plane(-mainCamera.transform.forward, new Vector3(0f, 0f, planeZ));
    }

    private void MoveProxyTo(Vector2 screenPosition)
    {
        Ray ray = mainCamera.ScreenPointToRay(screenPosition);
        if (projectionPlane.Raycast(ray, out float distance))
            proxyRenderer.transform.position = ray.GetPoint(distance);
    }
}
