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

    [Header("Nivel")]
    [SerializeField] private int level = 1;
    [SerializeField] private float xp = 0f;

    const float BaseFeedAmount = 20f;
    const float PlayEnergyCost = 10f;
    const float PlayAfinidadGain = 8f;
    const float NeglectAfinidadDecayPerSecond = 2f;
    const float XpPerFeed = 5f;
    const float XpPerPlay = 5f;
    const float XpPerLevelBase = 50f;
    const float DecayReductionPerLevel = 0.02f;
    const float MinDecayMultiplier = 0.2f;

    bool isSleeping;

    public int Level => level;
    public float Xp => xp;
    public float XpToNextLevel => level * XpPerLevelBase;

    public void SetSpecies(CreatureSpecies newSpecies, CreatureSaveState state)
    {
        species = newSpecies;
        hunger = state.hunger;
        energy = state.energy;
        affinity = state.affinity;
        isSleeping = state.isSleeping;
        level = state.level;
        xp = state.xp;
    }

    public CreatureSaveState CaptureState() => new CreatureSaveState
    {
        hunger = hunger,
        energy = energy,
        affinity = affinity,
        isSleeping = isSleeping,
        level = level,
        xp = xp
    };

    void Update()
    {
        if (species == null) return;

        float decayMultiplier = Mathf.Max(MinDecayMultiplier, 1f - DecayReductionPerLevel * (level - 1));

        float hungerDecay = species.hungerDecayPerSecond * decayMultiplier * (isSleeping ? species.hungerDecayMultiplierWhileSleeping : 1f);
        hunger = Mathf.Clamp(hunger - hungerDecay * Time.deltaTime, 0f, 100f);

        if (isSleeping)
            energy = Mathf.Clamp(energy + species.energyRegenPerSecondWhileSleeping * Time.deltaTime, 0f, 100f);
        else
            energy = Mathf.Clamp(energy - species.energyDecayPerSecond * decayMultiplier * Time.deltaTime, 0f, 100f);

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

        if (hungerGain > 0f)
            AddXp(XpPerFeed);
    }



    public void RewardFromMinigame(float energyCost, float affinityGain, float xpGain)
    {
        energy = Mathf.Clamp(energy - energyCost, 0f, 100f);
        affinity = Mathf.Clamp(affinity + affinityGain, 0f, 100f);
        AddXp(xpGain);
    }





    public void Play()
    {
        if (isSleeping) return;
        if (energy < PlayEnergyCost) return;
        energy = Mathf.Clamp(energy - PlayEnergyCost, 0f, 100f);
        affinity = Mathf.Clamp(affinity + PlayAfinidadGain, 0f, 100f);
        AddXp(XpPerPlay);
    }

    public void Sleep()
    {
        isSleeping = !isSleeping;
    }

    void AddXp(float amount)
    {
        xp += amount;
        while (xp >= XpToNextLevel)
        {
            xp -= XpToNextLevel;
            level++;
        }
    }
}
