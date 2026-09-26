using UnityEngine;
using UnityEngine.EventSystems;

[DisallowMultipleComponent]
public class FoodDragMediator : MonoBehaviour
{
    [Header("Cámara y Proyección")]
    [SerializeField] private Camera mainCamera;
    [Tooltip("Distancia de separación en Z hacia la cámara para asegurar que el sprite renderice delante del suelo 3D.")]
    [SerializeField] private float zOffsetTowardsCamera = 0.5f;

    [Header("Receptor")]
    [SerializeField] private CreatureFeedingReceiver feedingReceiver;

    [Header("Proxy Visual")]
    [SerializeField] private SpriteRenderer proxyRenderer;

    private Plane _projectionPlane;
    private FoodSlotUI _activeSlot;
    private float _computedZ;

    private void Awake()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        RecalculateProjectionPlane();

        if (proxyRenderer != null)
        {
            proxyRenderer.sortingOrder = 100;
            proxyRenderer.gameObject.SetActive(false);
        }
    }

    public void SetReceiver(CreatureFeedingReceiver receiver)
    {
        feedingReceiver = receiver;
        RecalculateProjectionPlane();
    }

    private void RecalculateProjectionPlane()
    {
        if (feedingReceiver != null)
        {
            Vector3 camToTarget = (feedingReceiver.transform.position - mainCamera.transform.position).normalized;
            Vector3 planePosition = feedingReceiver.transform.position - (camToTarget * zOffsetTowardsCamera);
            _computedZ = planePosition.z;
        }
        else
        {
            _computedZ = 0f;
        }

        _projectionPlane = new Plane(-mainCamera.transform.forward, new Vector3(0f, 0f, _computedZ));
    }

    public void RegisterSlot(FoodSlotUI slot)
    {
        slot.DragDispatcher.OnDragInitiated += HandleDragStarted;
        slot.DragDispatcher.OnDragUpdated += HandleDragUpdated;
        slot.DragDispatcher.OnDragEnded += HandleDragEnded;
    }

    private void HandleDragStarted(UIDragToWorldDispatcher dispatcher, PointerEventData eventData)
    {
        FoodSlotUI slot = dispatcher.GetComponent<FoodSlotUI>();
        if (!slot.HasStock) return;

        _activeSlot = slot;
        RecalculateProjectionPlane();

        proxyRenderer.sprite = slot.CurrentFood.icon;
        proxyRenderer.gameObject.SetActive(true);
        UpdateProxyPosition(eventData.position);
    }

    private void HandleDragUpdated(UIDragToWorldDispatcher dispatcher, PointerEventData eventData)
    {
        if (_activeSlot == null) return;
        UpdateProxyPosition(eventData.position);
    }

    private void HandleDragEnded(UIDragToWorldDispatcher dispatcher, PointerEventData eventData)
    {
        if (_activeSlot == null) return;

        if (feedingReceiver != null && feedingReceiver.IsPositionInFeedingZone(proxyRenderer.transform.position))
        {
            feedingReceiver.TryFeed(_activeSlot.CurrentFood);
        }

        proxyRenderer.gameObject.SetActive(false);
        _activeSlot = null;
    }

    private void UpdateProxyPosition(Vector2 screenPosition)
    {
        Ray ray = mainCamera.ScreenPointToRay(screenPosition);
        if (_projectionPlane.Raycast(ray, out float enterDistance))
        {
            proxyRenderer.transform.position = ray.GetPoint(enterDistance);
        }
    }
}