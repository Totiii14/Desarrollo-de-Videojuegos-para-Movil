using System;
using UnityEngine;

public class Creature : MonoBehaviour
{
    public event Action OnCreatureStateChanged;

    [Header("Especie")]
    [SerializeField] private CreatureSpecies species;
    public CreatureSpecies Species => species;

    [Header("Anclaje Visual (Hijo de la C�mara)")]
    [SerializeField] private Transform visualAnchor;
    private BaseCreature currentPuppet;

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
    const float PlayAfinidadGain = 8f;
    const float NeglectAfinidadDecayPerSecond = 2f;
    const float XpPerFeed = 5f;
    const float XpPerPlay = 5f;
    const float XpPerLevelBase = 50f;
    const float DecayReductionPerLevel = 0.02f;
    const float MinDecayMultiplier = 0.2f;
    const float NeglectAffinityThreshold = 30f;
    const float MaxNeglectDecayMultiplier = 1.5f;
    // Promedio de hambre/energía/afinidad por debajo del cual usa el idle "hurt"
    const float HurtStatsThreshold = 40f;

    bool isSleeping;

    public float AverageStats => (hunger + energy + affinity) / 3f;
    public bool IsHurt => AverageStats < HurtStatsThreshold;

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

    public int Level => level;
    public float Xp => xp;
    public float XpToNextLevel => level * XpPerLevelBase;


    void Awake()
    {
        if (feedingReceiver != null)
        {
            feedingReceiver.BindCreature(this, inventoryManager);

            FoodDragMediator mediator = FindAnyObjectByType<FoodDragMediator>();
            if (mediator != null)
            {
                mediator.SetReceiver(feedingReceiver);
            }
        }
    }



    public void SetSpecies(CreatureSpecies newSpecies, CreatureSaveState state)
    {
        species = newSpecies;
        hunger = state.hunger;
        energy = state.energy;
        affinity = state.affinity;
        isSleeping = state.isSleeping;
        level = state.level;
        xp = state.xp;
        isSleeping = false;

        // Los cosméticos son por criatura: el inventario necesita saber cuál está activa
        if (CosmeticInventoryManager.Instance != null)
            CosmeticInventoryManager.Instance.SetActiveSpecies(species != null ? species.speciesName : null);

        SpawnPuppet();

        OnCreatureStateChanged?.Invoke();
    }

    private void SpawnPuppet()
    {
        // 1. Destruir / Despawnear la marioneta visual anterior
        if (currentPuppet != null)
        {
            if (PoolManager.Instance != null)
                PoolManager.Instance.Despawn(currentPuppet.gameObject);
            else
                Destroy(currentPuppet.gameObject);

            currentPuppet = null;
        }

        // 2. Validación defensiva estricta
        if (species == null)
        {
            Debug.LogError("[Creature] Species es nulo al invocar SpawnPuppet.");
            return;
        }

        if (species.basePuppetPrefab == null)
        {
            Debug.LogError($"[Creature] La especie '{species.speciesName}' NO tiene asignado 'basePuppetPrefab' en su ScriptableObject.", species);
            return;
        }

        Transform parentAnchor = visualAnchor != null ? visualAnchor : transform;

        // 3. Instanciar nueva marioneta
        GameObject puppetObj;
        if (PoolManager.Instance != null)
            puppetObj = PoolManager.Instance.Spawn(species.basePuppetPrefab, parentAnchor.position, Quaternion.identity, parentAnchor);
        else
            puppetObj = Instantiate(species.basePuppetPrefab, parentAnchor);

        puppetObj.transform.localPosition = Vector3.zero;
        puppetObj.transform.localRotation = Quaternion.identity;
        puppetObj.transform.localScale = Vector3.one;

        // 4. Configurar componentes de la nueva marioneta
        currentPuppet = puppetObj.GetComponent<BaseCreature>();
        if (currentPuppet != null)
        {
            if (species.animationSet != null)
            {
                currentPuppet.InjectAnimationSet(species.animationSet);
            }
            currentPuppet.SetHurt(IsHurt);
            currentPuppet.SetSleeping(isSleeping);
            currentPuppet.RefreshCosmetics();
        }

        if (puppetObj.TryGetComponent<CreatureTouchHandler>(out var touchHandler))
        {
            touchHandler.RefreshReferences();
        }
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

        // Subir de nivel reduce el desgaste; una afinidad baja (descuido) lo acelera
        float levelMultiplier = Mathf.Max(MinDecayMultiplier, 1f - DecayReductionPerLevel * (level - 1));
        float neglectMultiplier = Mathf.Lerp(MaxNeglectDecayMultiplier, 1f, affinity / NeglectAffinityThreshold);
        float decayMultiplier = levelMultiplier * neglectMultiplier;

        float hungerDecay = species.hungerDecayPerSecond * decayMultiplier * (isSleeping ? species.hungerDecayMultiplierWhileSleeping : 1f);
        hunger = Mathf.Clamp(hunger - hungerDecay * Time.deltaTime, 0f, 100f);

        if (isSleeping)
            energy = Mathf.Clamp(energy + species.energyRegenPerSecondWhileSleeping * Time.deltaTime, 0f, 100f);
        else
            energy = Mathf.Clamp(energy - species.energyDecayPerSecond * decayMultiplier * Time.deltaTime, 0f, 100f);

        if (hunger <= 0f || (energy <= 0f && !isSleeping))
            affinity = Mathf.Clamp(affinity - NeglectAfinidadDecayPerSecond * Time.deltaTime, 0f, 100f);

        // Cubre tanto el desgaste como cualquier cambio de stats (feed, play, minijuegos)
        if (currentPuppet != null) currentPuppet.SetHurt(IsHurt);
    }

    public void Feed(FoodType food)
    {
        if (species == null) return;

        float hungerGain;
        float affinityDelta;
        bool isFavorite = false;
        bool isRejected = false; // <--- Nueva variable

        // 1. Evaluamos la preferencia independientemente de las barras
        switch (species.GetPreference(food))
        {
            case FoodPreferenceLevel.Favorite:
                hungerGain = BaseFeedAmount * 1.5f;
                affinityDelta = 6f;
                isFavorite = true;
                break;
            case FoodPreferenceLevel.Rejected:
                hungerGain = 0f;
                affinityDelta = -4f;
                isRejected = true; // <--- Marcamos que la odia
                break;
            default:
                hungerGain = BaseFeedAmount;
                affinityDelta = 3f;
                break;
        }

        // 2. Aplicamos matem�ticas
        hunger = Mathf.Clamp(hunger + hungerGain, 0f, 100f);
        affinity = Mathf.Clamp(affinity + affinityDelta, 0f, 100f);

        // 3. Feedback Visual basado puramente en el GUSTO, no en las matem�ticas
        if (currentPuppet != null)
        {
            if (isRejected)
            {
                currentPuppet.PlaySad(); // Solo hace animaci�n triste si realmente la odia
            }
            else
            {
                // Si la comida no es rechazada, siempre la come (incluso si ya estaba lleno)
                currentPuppet.PlayEat(isFavorite);
            }
        }

        if (!isRejected) AudioManager.Play(eatSound);

        if (hungerGain > 0f) AddXp(XpPerFeed);
        if (!isRejected) 
            QuestEvents.Report(QuestEventType.FeedCreature, 1, food != null ? food.foodName : "");
        OnCreatureStateChanged?.Invoke();
    }



    public void Pet()
    {
        if (isSleeping) return;

        affinity = Mathf.Clamp(affinity + 1f, 0f, 100f);
        QuestEvents.Report(QuestEventType.PetCreature);
        AudioManager.Play(petSound, overlap: false);
        if (currentPuppet != null) currentPuppet.PlayHappy();

        Debug.Log("[Creature] Pet recibido con �xito.");
        OnCreatureStateChanged?.Invoke();
    }

    public void RewardFromMinigame(float energyCost, float affinityGain, float xpGain)
    {
        energy = Mathf.Clamp(energy - energyCost, 0f, 100f);
        affinity = Mathf.Clamp(affinity + affinityGain, 0f, 100f);
        AddXp(xpGain);
        OnCreatureStateChanged?.Invoke();
    }

    public void Play()
    {
        if (isSleeping || energy < PlayEnergyCost) return;

        energy = Mathf.Clamp(energy - PlayEnergyCost, 0f, 100f);
        affinity = Mathf.Clamp(affinity + PlayAfinidadGain, 0f, 100f);
        AddXp(XpPerPlay);
        QuestEvents.Report(QuestEventType.PlayWithCreature);

        if (currentPuppet != null) currentPuppet.PlayHappy();
        OnCreatureStateChanged?.Invoke();
    }

    public void Sleep()
    {
        isSleeping = !isSleeping;
        if (isSleeping)
            QuestEvents.Report(QuestEventType.SleepCreature);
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

        OnCreatureStateChanged?.Invoke();
    }
}