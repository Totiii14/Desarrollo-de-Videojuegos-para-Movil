using System;
using UnityEngine;

public class Creature : MonoBehaviour
{
    public event Action OnCreatureStateChanged;

    [Header("Anclaje Visual (hijo de la cámara)")]
    [SerializeField] private Transform visualAnchor;

    [Header("Alimentación")]
    [SerializeField] private CreatureFeedingReceiver feedingReceiver;
    [SerializeField] private FoodInventoryManager inventoryManager;

    [Header("Sonidos")]
    [SerializeField] private AudioClip petSound;
    [SerializeField] private AudioClip sleepSound;
    [SerializeField] private AudioClip wakeSound;
    [SerializeField] private AudioClip eatSound;
    [SerializeField] private AudioClip levelUpSound;

    [Header("Stats (0-100)")]
    [Range(0, 100)] public float hunger = 80f;
    [Range(0, 100)] public float energy = 80f;
    [Range(0, 100)] public float affinity = 50f;

    [Header("Nivel")]
    [SerializeField] private int level = 1;
    [SerializeField] private float xp = 0f;

    const float BaseFeedAmount = 20f;
    const float PlayEnergyCost = 10f;
    const float PlayAffinityGain = 8f;
    const float NeglectAffinityDecayPerSecond = 2f;
    const float XpPerFeed = 5f;
    const float XpPerPlay = 5f;
    const float XpPerLevelBase = 50f;
    const float DecayReductionPerLevel = 0.02f;
    const float MinDecayMultiplier = 0.2f;
    const float NeglectAffinityThreshold = 30f;
    const float MaxNeglectDecayMultiplier = 1.5f;
    const float HurtStatsThreshold = 40f;
    const float DirtyAffinityThreshold = 50f;

    CreatureSpecies species;
    BaseCreature currentPuppet;
    bool isSleeping;

    public CreatureSpecies Species => species;
    public bool IsSleeping => isSleeping;
    public int Level => level;
    public float Xp => xp;
    public float XpToNextLevel => level * XpPerLevelBase;

    bool IsHurt => (hunger + energy + affinity) / 3f < HurtStatsThreshold;
    float DirtinessFactor => Mathf.InverseLerp(DirtyAffinityThreshold, 0f, affinity);

    void Awake()
    {
        if (feedingReceiver == null) return;

        feedingReceiver.BindCreature(this, inventoryManager);

        FoodDragMediator mediator = FindAnyObjectByType<FoodDragMediator>();
        if (mediator != null) mediator.SetReceiver(feedingReceiver);
    }

    void OnEnable()
    {
        if (CosmeticInventoryManager.Instance != null)
            CosmeticInventoryManager.Instance.OnEquipmentChanged += HandleEquipmentChanged;
    }

    void OnDisable()
    {
        if (CosmeticInventoryManager.Instance != null)
            CosmeticInventoryManager.Instance.OnEquipmentChanged -= HandleEquipmentChanged;
    }

    void HandleEquipmentChanged()
    {
        if (currentPuppet != null) currentPuppet.RefreshCosmetics();
    }

    public void SetSpecies(CreatureSpecies newSpecies, CreatureSaveState state)
    {
        species = newSpecies;
        hunger = state.hunger;
        energy = state.energy;
        affinity = state.affinity;
        level = state.level;
        xp = state.xp;
        isSleeping = false;

        if (CosmeticInventoryManager.Instance != null)
            CosmeticInventoryManager.Instance.SetActiveSpecies(species != null ? species.speciesName : null);

        SpawnPuppet();
        OnCreatureStateChanged?.Invoke();
    }

    void SpawnPuppet()
    {
        if (currentPuppet != null)
        {
            if (PoolManager.Instance != null) PoolManager.Instance.Despawn(currentPuppet.gameObject);
            else Destroy(currentPuppet.gameObject);
            currentPuppet = null;
        }

        if (species == null || species.basePuppetPrefab == null)
        {
            Debug.LogError($"[Creature] La especie '{(species != null ? species.speciesName : "null")}' no tiene basePuppetPrefab asignado.", species);
            return;
        }

        Transform parentAnchor = visualAnchor != null ? visualAnchor : transform;

        GameObject puppetObj = PoolManager.Instance != null
            ? PoolManager.Instance.Spawn(species.basePuppetPrefab, parentAnchor.position, Quaternion.identity, parentAnchor)
            : Instantiate(species.basePuppetPrefab, parentAnchor);

        puppetObj.transform.localPosition = Vector3.zero;
        puppetObj.transform.localRotation = Quaternion.identity;
        puppetObj.transform.localScale = Vector3.one;

        currentPuppet = puppetObj.GetComponent<BaseCreature>();
        if (currentPuppet == null) return;

        if (species.animationSet != null) currentPuppet.InjectAnimationSet(species.animationSet);
        currentPuppet.SetHurt(IsHurt);
        currentPuppet.SetDirtiness(DirtinessFactor);
        currentPuppet.SetSleeping(isSleeping);
        currentPuppet.RefreshCosmetics();
    }

    public CreatureSaveState CaptureState() => new CreatureSaveState
    {
        hunger = hunger,
        energy = energy,
        affinity = affinity,
        level = level,
        xp = xp
    };

    void Update()
    {
        if (species == null) return;

        float levelMultiplier = Mathf.Max(MinDecayMultiplier, 1f - DecayReductionPerLevel * (level - 1));
        float neglectMultiplier = Mathf.Lerp(MaxNeglectDecayMultiplier, 1f, affinity / NeglectAffinityThreshold);
        float decayMultiplier = levelMultiplier * neglectMultiplier;

        float hungerDecay = species.hungerDecayPerSecond * decayMultiplier * (isSleeping ? species.hungerDecayMultiplierWhileSleeping : 1f);
        hunger = Clamp100(hunger - hungerDecay * Time.deltaTime);

        if (isSleeping)
            energy = Clamp100(energy + species.energyRegenPerSecondWhileSleeping * Time.deltaTime);
        else
            energy = Clamp100(energy - species.energyDecayPerSecond * decayMultiplier * Time.deltaTime);

        if (hunger <= 0f || (energy <= 0f && !isSleeping))
            affinity = Clamp100(affinity - NeglectAffinityDecayPerSecond * Time.deltaTime);

        if (currentPuppet != null)
        {
            currentPuppet.SetHurt(IsHurt);
            currentPuppet.SetDirtiness(DirtinessFactor);
        }
    }

    public void Feed(FoodType food)
    {
        if (species == null) return;

        FoodPreferenceLevel preference = species.GetPreference(food);
        float hungerGain;
        float affinityDelta;

        switch (preference)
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

        hunger = Clamp100(hunger + hungerGain);
        affinity = Clamp100(affinity + affinityDelta);

        if (preference == FoodPreferenceLevel.Rejected)
        {
            if (currentPuppet != null) currentPuppet.PlaySad();
        }
        else
        {
            if (currentPuppet != null) currentPuppet.PlayEat();
            AudioManager.Play(eatSound);
            AddXp(XpPerFeed);
            QuestEvents.Report(QuestEventType.FeedCreature, 1, food != null ? food.foodName : "");
        }

        OnCreatureStateChanged?.Invoke();
    }

    public void Pet()
    {
        if (isSleeping) return;

        affinity = Clamp100(affinity + 1f);
        QuestEvents.Report(QuestEventType.PetCreature);
        AudioManager.Play(petSound, overlap: false);
        if (currentPuppet != null) currentPuppet.PlayHappy();

        OnCreatureStateChanged?.Invoke();
    }

    public void RewardFromMinigame(float energyCost, float affinityGain, float xpGain)
    {
        energy = Clamp100(energy - energyCost);
        affinity = Clamp100(affinity + affinityGain);
        AddXp(xpGain);
        OnCreatureStateChanged?.Invoke();
    }

    public void Play()
    {
        if (isSleeping || energy < PlayEnergyCost) return;

        energy = Clamp100(energy - PlayEnergyCost);
        affinity = Clamp100(affinity + PlayAffinityGain);
        AddXp(XpPerPlay);
        QuestEvents.Report(QuestEventType.PlayWithCreature);

        if (currentPuppet != null) currentPuppet.PlayHappy();
        OnCreatureStateChanged?.Invoke();
    }

    public void Sleep()
    {
        isSleeping = !isSleeping;
        if (isSleeping) QuestEvents.Report(QuestEventType.SleepCreature);

        AudioManager.Play(isSleeping ? sleepSound : wakeSound);
        if (currentPuppet != null) currentPuppet.SetSleeping(isSleeping);
        OnCreatureStateChanged?.Invoke();
    }

    void AddXp(float amount)
    {
        xp += amount;
        while (xp >= XpToNextLevel)
        {
            xp -= XpToNextLevel;
            level++;
            QuestEvents.Report(QuestEventType.LevelUp);
            AudioManager.Play(levelUpSound, overlap: false);
            if (currentPuppet != null) currentPuppet.PlayHappy();
        }
    }

    static float Clamp100(float value) => Mathf.Clamp(value, 0f, 100f);
}