using UnityEngine;

public class Creature : MonoBehaviour
{
    [Header("Identidad")]
    [SerializeField] private string creatureName = "Placeholder";

    [Header("Stats (0-100)")]
    [Range(0, 100)] public float hunger = 80f;
    [Range(0, 100)] public float energy = 80f;
    [Range(0, 100)] public float affinity = 50f;

    [Header("Decaimiento por segundo")]
    [SerializeField] private float hungerDecayPerSecond = 0.5f;
    [SerializeField] private float energyDecayPerSecond = 0.3f;

    [Header("Sueño")]
    [SerializeField] private float energyRegenPerSecondWhileSleeping = 8f;
    [SerializeField] private float hungerDecayMultiplierWhileSleeping = 0.2f;

    const float FeedAmount = 20f;
    const float PlayEnergyCost = 10f;
    const float PlayAfinidadGain = 8f;
    const float NeglectAfinidadDecayPerSecond = 2f;

    bool isSleeping;

    void Update()
    {
        float hungerDecay = hungerDecayPerSecond * (isSleeping ? hungerDecayMultiplierWhileSleeping : 1f);
        hunger = Mathf.Clamp(hunger - hungerDecay * Time.deltaTime, 0f, 100f);

        if (isSleeping)
            energy = Mathf.Clamp(energy + energyRegenPerSecondWhileSleeping * Time.deltaTime, 0f, 100f);
        else
            energy = Mathf.Clamp(energy - energyDecayPerSecond * Time.deltaTime, 0f, 100f);

        if (hunger <= 0f || (energy <= 0f && !isSleeping))
            affinity = Mathf.Clamp(affinity - NeglectAfinidadDecayPerSecond * Time.deltaTime, 0f, 100f);
    }

    public void Feed()
    {
        hunger = Mathf.Clamp(hunger + FeedAmount, 0f, 100f);
        affinity = Mathf.Clamp(affinity + 3f, 0f, 100f);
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
