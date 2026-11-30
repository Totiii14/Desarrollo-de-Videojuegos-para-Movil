using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Arrastre vertical: saca el elemento hacia el mundo. Horizontal: se lo pasa al scroll de la lista.
[RequireComponent(typeof(Image))]
public class UIDragToWorldDispatcher : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public event Action<UIDragToWorldDispatcher, PointerEventData> OnDragInitiated;
    public event Action<UIDragToWorldDispatcher, PointerEventData> OnDragUpdated;
    public event Action<UIDragToWorldDispatcher, PointerEventData> OnDragEnded;

    private ScrollRect parentScrollRect;
    private bool isDraggingToWorld;

    private void Awake()
    {
        parentScrollRect = GetComponentInParent<ScrollRect>();
    }

    // Decide hacia dónde va el gesto según su primer movimiento
    public void OnBeginDrag(PointerEventData eventData)
    {
        isDraggingToWorld = Mathf.Abs(eventData.delta.y) > Mathf.Abs(eventData.delta.x);

        if (isDraggingToWorld) OnDragInitiated?.Invoke(this, eventData);
        else ForwardToScroll(eventData, ExecuteEvents.beginDragHandler);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isDraggingToWorld) OnDragUpdated?.Invoke(this, eventData);
        else ForwardToScroll(eventData, ExecuteEvents.dragHandler);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (isDraggingToWorld) OnDragEnded?.Invoke(this, eventData);
        else ForwardToScroll(eventData, ExecuteEvents.endDragHandler);

        isDraggingToWorld = false;
    }

    private void ForwardToScroll<T>(PointerEventData eventData, ExecuteEvents.EventFunction<T> handler) where T : IEventSystemHandler
    {
        if (parentScrollRect != null)
            ExecuteEvents.Execute(parentScrollRect.gameObject, eventData, handler);
    }
}
