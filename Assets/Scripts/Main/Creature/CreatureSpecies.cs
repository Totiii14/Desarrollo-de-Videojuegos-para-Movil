using System;
using UnityEngine;

// Cuánto le gusta una comida a una especie
public enum FoodPreferenceLevel { Favorite, Neutral, Rejected }

// Una comida con la preferencia que tiene la especie por ella
[Serializable]
public struct FoodPreference
{
    public FoodType food;
    public FoodPreferenceLevel preference;
}

// El títere que usa la especie en los minijuegos, según la perspectiva que pidan (por ejemplo, de costado)
[Serializable]
public struct SpeciesPuppetEntry
{
    public PuppetViewProfile profile;
    public GameObject puppetPrefab;
}

// Todos los datos de una especie de mascota: su títere, sus animaciones,
// qué tan rápido se le gastan los stats y qué comidas le gustan.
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

    // Qué le parece esta comida; si no está en la lista, le da igual (neutral)
    public FoodPreferenceLevel GetPreference(FoodType food)
    {
        foreach (FoodPreference pref in foodPreferences)
        {
            if (pref.food == food)
                return pref.preference;
        }
        return FoodPreferenceLevel.Neutral;
    }

    // El títere para la perspectiva que pide un minijuego; si no hay uno exacto, devuelve el primero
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
