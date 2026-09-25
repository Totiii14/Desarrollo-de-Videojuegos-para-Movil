using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Despachador agnóstico de UI. Redirige el drag al ScrollRect si es horizontal, 
/// o dispara eventos hacia el mediador 3D/2D si el drag es vertical.
/// </summary>
[RequireComponent(typeof(Image))]
public class UIDragToWorldDispatcher : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public event Action<UIDragToWorldDispatcher, PointerEventData> OnDragInitiated;
    public event Action<UIDragToWorldDispatcher, PointerEventData> OnDragUpdated;
    public event Action<UIDragToWorldDispatcher, PointerEventData> OnDragEnded;

    [Header("Configuración de Gesto")]
    [Tooltip("ScrollRect padre. Si es nulo, se resuelve automáticamente en Awake/Initialize.")]
    [SerializeField] private ScrollRect parentScrollRect;

    private bool _isDraggingToWorld;

    private void Awake()
    {
        if (parentScrollRect == null)
            parentScrollRect = GetComponentInParent<ScrollRect>();
    }

    /// <summary>
    /// Inyección de dependencias explícita para prefabs instanciados dinámicamente.
    /// </summary>
    public void SetParentScrollRect(ScrollRect scrollRect)
    {
        parentScrollRect = scrollRect;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        _isDraggingToWorld = Mathf.Abs(eventData.delta.y) > Mathf.Abs(eventData.delta.x);

        if (!_isDraggingToWorld)
        {
            if (parentScrollRect != null)
                ExecuteEvents.Execute(parentScrollRect.gameObject, eventData, ExecuteEvents.beginDragHandler);
            return;
        }

        OnDragInitiated?.Invoke(this, eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_isDraggingToWorld)
        {
            if (parentScrollRect != null)
                ExecuteEvents.Execute(parentScrollRect.gameObject, eventData, ExecuteEvents.dragHandler);
            return;
        }

        OnDragUpdated?.Invoke(this, eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!_isDraggingToWorld)
        {
            if (parentScrollRect != null)
                ExecuteEvents.Execute(parentScrollRect.gameObject, eventData, ExecuteEvents.endDragHandler);
            return;
        }

        OnDragEnded?.Invoke(this, eventData);
        _isDraggingToWorld = false;
    }
}