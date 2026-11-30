using System;
using UnityEngine;

// Cuánto le gusta una comida
public enum FoodPreferenceLevel { Favorite, Neutral, Rejected }

[Serializable]
public struct FoodPreference
{
    public FoodType food;
    public FoodPreferenceLevel preference;
}

[Serializable]
public struct SpeciesPuppetEntry
{
    public PuppetViewProfile profile;
    public GameObject puppetPrefab;
}

[CreateAssetMenu(fileName = "NewCreatureSpecies", menuName = "Criaturas/Especie")]
public class CreatureSpecies : ScriptableObject
{
    public string speciesName = "Placeholder";

    [Header("Títere para la Base")]
    public GameObject basePuppetPrefab;

    [Header("Set de Animaciones")]
    public CreatureAnimationSet animationSet;

    [Header("Títeres para Minijuegos")]
    [SerializeField] private SpeciesPuppetEntry[] minigamePuppets;

    [Header("Desgaste por segundo")]
    public float hungerDecayPerSecond = 0.5f;
    public float energyDecayPerSecond = 0.3f;

    [Header("Sueño")]
    public float energyRegenPerSecondWhileSleeping = 8f;
    public float hungerDecayMultiplierWhileSleeping = 0.2f;

    [Header("Preferencias de comida")]
    public FoodPreference[] foodPreferences;

    public FoodPreferenceLevel GetPreference(FoodType food)
    {
        foreach (FoodPreference pref in foodPreferences)
        {
            if (pref.food == food)
                return pref.preference;
        }
        return FoodPreferenceLevel.Neutral;
    }

    // El títere para la vista lateral que pide un minijuego
    public GameObject GetPuppetPrefab(PuppetViewProfile profile)
    {
        if (minigamePuppets == null || minigamePuppets.Length == 0) return null;

        foreach (SpeciesPuppetEntry entry in minigamePuppets)
        {
            if (entry.profile == profile)
                return entry.puppetPrefab;
        }
        return minigamePuppets[0].puppetPrefab;
    }
}
