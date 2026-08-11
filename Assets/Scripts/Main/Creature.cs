using UnityEngine;

public class Creature : MonoBehaviour
{
    [Header("Especie")]
    [SerializeField] private CreatureSpecies species;
    public CreatureSpecies Species => species;

    [Header("Stats (0-100)")]
    [Range(0, 100)] public float hunger = 80f;
    [Range(0, 100)] public float energy = 80f;
    [Range(0, 100)] public float affinity = 50f;

    const float BaseFeedAmount = 20f;
    const float PlayEnergyCost = 10f;
    const float PlayAfinidadGain = 8f;
    const float NeglectAfinidadDecayPerSecond = 2f;

    bool isSleeping;


    public void SetSpecies(CreatureSpecies newSpecies, CreatureSaveState state)
    {
        species = newSpecies;
        hunger = state.hunger;
        energy = state.energy;
        affinity = state.affinity;
        isSleeping = state.isSleeping;
    }

    public CreatureSaveState CaptureState() => new CreatureSaveState
    {
        hunger = hunger,
        energy = energy,
        affinity = affinity,
        isSleeping = isSleeping
    };

    void Update()
    {
        if (species == null) return;

        float hungerDecay = species.hungerDecayPerSecond * (isSleeping ? species.hungerDecayMultiplierWhileSleeping : 1f);
        hunger = Mathf.Clamp(hunger - hungerDecay * Time.deltaTime, 0f, 100f);

        if (isSleeping)
            energy = Mathf.Clamp(energy + species.energyRegenPerSecondWhileSleeping * Time.deltaTime, 0f, 100f);
        else
            energy = Mathf.Clamp(energy - species.energyDecayPerSecond * Time.deltaTime, 0f, 100f);

        if (hunger <= 0f || (energy <= 0f && !isSleeping))
            affinity = Mathf.Clamp(affinity - NeglectAfinidadDecayPerSecond * Time.deltaTime, 0f, 100f);
    }

    public void Feed(FoodType food)
    {
        if (species == null) return;

        float hungerGain;
        float affinityDelta;

        switch (species.GetPreference(food))
        {
            case FoodPreferenceLevel.Favorite:
                hungerGain = BaseFeedAmount * 1.5f;
                affinityDelta = 6f;
                break;
            case FoodPreferenceLevel.Rejected:
                hungerGain = 0f;
                affinityDelta = -4f;
                break;
            default:
                hungerGain = BaseFeedAmount;
                affinityDelta = 3f;
                break;
        }

        hunger = Mathf.Clamp(hunger + hungerGain, 0f, 100f);
        affinity = Mathf.Clamp(affinity + affinityDelta, 0f, 100f);
    }

    public void Play()
    {
        if (energy < PlayEnergyCost) return;
        energy = Mathf.Clamp(energy - PlayEnergyCost, 0f, 100f);
        affinity = Mathf.Clamp(affinity + PlayAfinidadGain, 0f, 100f);
    }

    public void Sleep()
    {
        isSleeping = !isSleeping;
    }
}
