using UnityEngine;

// Lzona alrededor de este objeto donde se puede soltar comida.
[DisallowMultipleComponent]
public class CreatureFeedingReceiver : MonoBehaviour
{
    [Header("Dependencias")]
    [SerializeField] private Creature creature;
    [SerializeField] private FoodInventoryManager inventoryManager;

    [Header("Detección")]
    [SerializeField] private float feedingRadius = 0.8f;

    public bool IsPositionInFeedingZone(Vector3 worldPosition)
    {
        return Vector3.Distance(transform.position, worldPosition) <= feedingRadius;
    }

    // Gasta una unidad de la comida y se la da a la mascota
    public bool TryFeed(FoodType food)
    {
        if (food == null || creature.Species == null) return false;
        if (!inventoryManager.TryConsume(food)) return false;

        creature.Feed(food);
        return true;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, feedingRadius);
    }
}
