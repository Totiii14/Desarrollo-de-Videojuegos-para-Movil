using System;
using UnityEngine;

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

    [Header("Progresión")]
    [Tooltip("Nivel general del jugador necesario para encontrarla en la exploración.")]
    [Min(1)] public int requiredPlayerLevel = 1;

    [Header("Puppet para la Base (Visual 2D/3D)")]
    public GameObject basePuppetPrefab;

    [Header("Set de Animaciones")]
    public CreatureAnimationSet animationSet;

    [Header("Puppets para Minijuegos")]
    [SerializeField] private SpeciesPuppetEntry[] minigamePuppets;

    [Header("Decaimiento por segundo")]
    public float hungerDecayPerSecond = 0.5f;
    public float energyDecayPerSecond = 0.3f;

    [Header("Sueño")]
    public float energyRegenPerSecondWhileSleeping = 8f;
    public float hungerDecayMultiplierWhileSleeping = 0.2f;

    [Header("Preferencias de comida")]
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

    public GameObject GetPuppetPrefab(PuppetViewProfile profile)
    {
        if (minigamePuppets == null || minigamePuppets.Length == 0) return null;

        for (int i = 0; i < minigamePuppets.Length; i++)
        {
            if (minigamePuppets[i].profile == profile)
                return minigamePuppets[i].puppetPrefab;
        }

        return minigamePuppets[0].puppetPrefab;
    }
}