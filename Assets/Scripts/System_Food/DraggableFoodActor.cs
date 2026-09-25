using TMPro;
using UnityEngine;

/// <summary>
/// Representación world-space de un slot de comida. Su posición "de reposo"
/// (dentro del carrusel) es siempre AUTORITATIVA del FoodCarouselController
/// (ver <see cref="SetSlotLocalPosition"/>); este componente sólo toma el
/// control de su propio transform mientras está en estado Lifted o Returning.
///
/// Diseño deliberado: NO hace su propio polling de Pointer.current. La
/// decisión de "esto es un scroll" vs "esto es un despegue hacia la
/// criatura" vive centralizada en FoodCarouselController (ver comentario en
/// ese archivo) para eliminar carreras entre dos componentes leyendo el
/// mismo gesto táctil. El collider de este actor SÍ es lo que el carrusel
/// usa para el raycast/OverlapPoint que "detecta el toque" — el requisito de
/// detección por colisión se cumple a nivel de collider, la orquestación del
/// gesto se cumple a nivel de sistema.
/// </summary>
public class DraggableFoodActor : MonoBehaviour
{
    enum ActorState { Idle, Lifted, Returning }

    [Header("Referencias visuales")]
    [SerializeField] private SpriteRenderer iconRenderer;
    [SerializeField] private TMP_Text countLabel; // TextMeshPro (3D), world space — NO TextMeshProUGUI
    [SerializeField] private Collider2D hitCollider;

    [Header("Retorno a slot (interpolación libre de allocations)")]
    [SerializeField] private float returnSpeed = 10f; // unidades de mundo / segundo
    [SerializeField] private float snapDistanceSqr = 0.0004f; // ~2cm, umbral para considerar "llegó"

    static readonly Color DepletedTint = new Color(1f, 1f, 1f, 0.35f);

    public FoodType Food { get; private set; }
    public Collider2D HitCollider => hitCollider;
    public bool HasStock { get; private set; }
    public bool IsIdle => state == ActorState.Idle;

    CreatureFeedingReceiver feedingReceiver;
    Vector3 slotLocalPosition;
    ActorState state = ActorState.Idle;




    /// <summary>Llamado UNA vez por el carrusel al instanciar el slot.</summary>
    public void Bind(FoodType food, CreatureFeedingReceiver receiver)
    {
        Food = food;
        feedingReceiver = receiver;

        if (iconRenderer != null && food != null)
            iconRenderer.sprite = food.icon;
    }





    /// <summary>
    /// Refresca stock/etiqueta. Se llama sólo ante FoodInventoryManager.OnInventoryChanged,
    /// nunca por frame, así que el ToString() del contador es un costo aceptado y aislado.
    /// </summary>
    public void Refresh(int count)
    {
        HasStock = count > 0;
        if (countLabel != null)
        {
            // Zero-Allocation nativo de TextMeshPro
            countLabel.SetText("{0}", count);
        }
        if (iconRenderer != null)
        {
            iconRenderer.color = HasStock ? Color.white : DepletedTint;
        }
    }


    /// <summary>
    /// Posición local autorizada por el carrusel (índice de slot + scrollOffset).
    /// Si el actor está Idle, se aplica de inmediato; si está Lifted/Returning,
    /// sólo se memoriza como destino para cuando termine su propio gesto.
    /// </summary>
    public void SetSlotLocalPosition(Vector3 localPos)
    {
        slotLocalPosition = localPos;
        if (state == ActorState.Idle)
            transform.localPosition = localPos;
    }


    public void BeginLift(Vector3 worldPosOnCreaturePlane)
    {
        if (!HasStock) return;
        state = ActorState.Lifted;
        transform.position = worldPosOnCreaturePlane;
    }


    public void UpdateLift(Vector3 worldPosOnCreaturePlane)
    {
        if (state != ActorState.Lifted) return;
        transform.position = worldPosOnCreaturePlane;
    }



    /// <summary>
    /// Se llama al soltar el input. Ejecuta la comprobación espacial sobre el
    /// receptor de la mascota y, si corresponde, invoca la alimentación.
    /// Siempre termina en Returning (aceptado o no: el slot vuelve a su lugar).
    /// </summary>
    public void EndLift()
    {
        if (state != ActorState.Lifted) return;

        bool hitCreature = feedingReceiver != null && feedingReceiver.IsPositionInFeedingZone(transform.position);

        if (hitCreature)
        {
            feedingReceiver.TryFeed(Food);
        }

        state = ActorState.Returning;
    }


    /// <summary>Cancelación defensiva (ej. si el carrusel pierde el input a mitad de gesto).</summary>
    public void CancelLift()
    {
        if (state == ActorState.Lifted) state = ActorState.Returning;
    }






    void Update()
    {
        if (state != ActorState.Returning) return;

        Vector3 targetWorld = transform.parent != null
            ? transform.parent.TransformPoint(slotLocalPosition)
            : slotLocalPosition;

        transform.position = Vector3.MoveTowards(transform.position, targetWorld, returnSpeed * Time.deltaTime);

        if ((transform.position - targetWorld).sqrMagnitude <= snapDistanceSqr)
        {
            transform.localPosition = slotLocalPosition;
            state = ActorState.Idle;
        }
    }
}