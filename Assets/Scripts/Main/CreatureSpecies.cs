using System;
using UnityEngine;

public enum FoodPreferenceLevel { Favorite, Neutral, Rejected }

[Serializable]
public struct FoodPreference
{
    public FoodType food;
    public FoodPreferenceLevel preference;
}

[CreateAssetMenu(fileName = "NewCreatureSpecies", menuName = "Criaturas/Especie")]
public class CreatureSpecies : ScriptableObject
{
    public string speciesName = "Placeholder";
    public GameObject minigamePuppetPrefab;

    [Header("Decaimiento por segundo")]
    public float hungerDecayPerSecond = 0.5f;
    public float energyDecayPerSecond = 0.3f;

    [Header("Sueño")]
    public float energyRegenPerSecondWhileSleeping = 8f;
    public float hungerDecayMultiplierWhileSleeping = 0.2f;

    [Header("Preferencias de comida (lo que no está listado se va a tratar como Neutral)")]
    public FoodPreference[] foodPreferences;

    public FoodPreferenceLevel GetPreference(FoodType food)
    {
        foreach (var pref in foodPreferences)
        {
            if (pref.food == food)
                return pref.preference;
        }
        return FoodPreferenceLevel.Neutral;
    }
}
