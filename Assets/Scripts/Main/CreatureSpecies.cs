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

    [Header("Puppets para Minijuegos")]
    [SerializeField] private SpeciesPuppetEntry[] minigamePuppets;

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



    /// <summary>
    /// Busca el prefab de marioneta correspondiente al perfil solicitado.
    /// Si no existe, realiza un fallback al primer elemento de la lista.
    /// </summary>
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
