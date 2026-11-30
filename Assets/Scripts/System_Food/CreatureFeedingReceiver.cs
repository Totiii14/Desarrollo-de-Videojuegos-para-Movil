using UnityEngine;

// La "boca" de la mascota: una zona alrededor de este objeto donde se puede soltar comida.
// Si la comida cae adentro, la descuenta del inventario y se la da a la mascota.
[DisallowMultipleComponent]
public class CreatureFeedingReceiver : MonoBehaviour
{
    [Header("Dependencias")]
    [SerializeField] private Creature creature;
    [SerializeField] private FoodInventoryManager inventoryManager;

    [Header("Detección")]
    [SerializeField] private float feedingRadius = 0.8f;

    // ¿Esta posición del mundo cae dentro de la zona para dar de comer?
    public bool IsPositionInFeedingZone(Vector3 worldPosition)
    {
        return Vector3.Distance(transform.position, worldPosition) <= feedingRadius;
    }

    // Gasta una unidad de la comida y se la da a la mascota. Devuelve false si no había.
    public bool TryFeed(FoodType food)
    {
        if (food == null || creature.Species == null) return false;
        if (!inventoryManager.TryConsume(food)) return false;

        creature.Feed(food);
        return true;
    }

    // Dibuja la zona en el editor al seleccionar el objeto
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, feedingRadius);
    }
}
