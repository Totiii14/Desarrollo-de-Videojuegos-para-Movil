using System;
using UnityEngine;

[DisallowMultipleComponent]
public class CreatureFeedingReceiver : MonoBehaviour
{
    [Header("Dependencias")]
    [SerializeField] private Creature creature;
    [SerializeField] private FoodInventoryManager inventoryManager;

    public event Action<FoodType, FoodPreferenceLevel> OnFoodAccepted;
    public event Action<FoodType> OnFoodRejected;

    [Header("Detección")]
    [Tooltip("Radio de detección esférico en unidades de mundo centrado en este objeto.")]
    [SerializeField] private float feedingRadius = 0.8f;

    public void BindCreature(Creature targetCreature, FoodInventoryManager targetInventory)
    {
        creature = targetCreature;
        inventoryManager = targetInventory;
    }

    public bool IsPositionInFeedingZone(Vector3 worldPosition)
    {
        return Vector3.Distance(transform.position, worldPosition) <= feedingRadius;
    }

    public bool TryFeed(FoodType food)
    {
        if (food == null || creature == null || creature.Species == null) return false;

        FoodPreferenceLevel preference = creature.Species.GetPreference(food);

        if (inventoryManager == null || !inventoryManager.TryConsume(food)) return false;

        creature.Feed(food);

        if (preference == FoodPreferenceLevel.Rejected)
            OnFoodRejected?.Invoke(food);
        else
            OnFoodAccepted?.Invoke(food, preference);

        return true;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, feedingRadius);
    }
}