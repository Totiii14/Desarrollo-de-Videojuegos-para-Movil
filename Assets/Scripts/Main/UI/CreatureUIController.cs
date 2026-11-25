using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class CreatureUIController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Creature creature;
    [SerializeField] private FoodInventoryManager inventory;

    [Header("UI - Sliders")]
    [SerializeField] private Slider hungerSlider;
    [SerializeField] private Slider energySlider;
    [SerializeField] private Slider affinitySlider;

    [Header("UI - food")]
    [SerializeField] private FoodType[] foodTypes;
    [SerializeField] private Button[] feedButtons;
    [SerializeField] private TMP_Text feedFeedbackText;
    [SerializeField] private float feedFeedbackDuration = 2.5f;

    Coroutine clearFeedbackCoroutine;

    [Header("UI - buttons")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button sleepButton;

    [Header("UI - level")]
    [SerializeField] private TMP_Text levelLabel;
    [SerializeField] private Slider xpSlider;

    [Header("Slider anim")]
    [SerializeField] private float sliderAnimationDuration = 0.3f;
    [SerializeField] private float refreshInterval = 1f;

    [Header("Stat icon colors")]
    [Tooltip("Tinte del fondo (ícono vacío). Un gris oscuro semitransparente lo deja apagado.")]
    [SerializeField] private Color statEmptyTint = new Color(0.35f, 0.33f, 0.33f, 0.75f);
    [Tooltip("Tinte del relleno. Blanco = color original del ícono.")]
    [SerializeField] private Color statFillTint = Color.white;

    void Awake()
    {
        ApplyStatIconTints(hungerSlider);
        ApplyStatIconTints(energySlider);
        ApplyStatIconTints(affinitySlider);
    }

    void ApplyStatIconTints(Slider slider)
    {
        if (slider == null) return;

        if (slider.fillRect != null && slider.fillRect.TryGetComponent(out Image fill))
            fill.color = statFillTint;

        Transform bg = slider.transform.Find("Background");
        if (bg != null && bg.TryGetComponent(out Image background))
            background.color = statEmptyTint;
    }

    void OnEnable()
    {
        if (creature != null)
            creature.OnCreatureStateChanged += HandleStateChangedImmediate;

        if (PlayerProgressionManager.Instance != null)
            PlayerProgressionManager.Instance.OnProgressChanged += HandleStateChangedImmediate;

        RefreshAllBars(instant: true);
    }

    void OnDisable()
    {
        if (creature != null)
            creature.OnCreatureStateChanged -= HandleStateChangedImmediate;

        if (PlayerProgressionManager.Instance != null)
            PlayerProgressionManager.Instance.OnProgressChanged -= HandleStateChangedImmediate;

        StopAllCoroutines();

        if (hungerSlider != null) hungerSlider.DOKill();
        if (energySlider != null) energySlider.DOKill();
        if (affinitySlider != null) affinitySlider.DOKill();
        if (xpSlider != null) xpSlider.DOKill();
    }




    void Start()
    {
        int foodButtonCount = Mathf.Min(foodTypes.Length, feedButtons.Length);
        for (int i = 0; i < foodButtonCount; i++)
        {
            int index = i;
            feedButtons[index].onClick.AddListener(() => OnFeed(foodTypes[index]));
        }

        if (playButton != null) playButton.onClick.AddListener(OnPlayPressed);
        if (sleepButton != null) sleepButton.onClick.AddListener(OnSleepPressed);

        RefreshAllBars(instant: true);
        StartCoroutine(PassiveUIRefreshRoutine());
    }

    void HandleStateChangedImmediate()
    {
        RefreshAllBars(instant: false);
    }

    void OnFeed(FoodType food)
    {
        if (inventory == null)
        {
            SetFeedFeedback("Error: Inventario no asignado.");
            return;
        }

        if (inventory.TryConsume(food))
        {
            creature.Feed(food);
            SetFeedFeedback("");
        }
        else
        {
            SetFeedFeedback("No tenés esa comida.");
            if (feedFeedbackText != null) feedFeedbackText.transform.DOShakePosition(0.3f, 10f);
        }
    }

    void OnPlayPressed() => creature.Play();
    void OnSleepPressed() => creature.Sleep();

    IEnumerator PassiveUIRefreshRoutine()
    {
        WaitForSeconds wait = new WaitForSeconds(refreshInterval);
        while (true)
        {
            yield return wait;
            RefreshAllBars(instant: false);
        }
    }

    public void RefreshAllBars(bool instant)
    {
        if (creature == null) return;

        float targetHunger = Mathf.Clamp01(creature.hunger / 100f);
        float targetEnergy = Mathf.Clamp01(creature.energy / 100f);
        float targetAffinity = Mathf.Clamp01(creature.affinity / 100f);

        // Cálculo normalizado de XP de la mascota (0.0 a 1.0)
        float targetXp = creature.XpToNextLevel > 0f ? Mathf.Clamp01(creature.Xp / creature.XpToNextLevel) : 0f;

        if (instant)
        {
            if (hungerSlider != null) { hungerSlider.DOKill(); hungerSlider.value = targetHunger; }
            if (energySlider != null) { energySlider.DOKill(); energySlider.value = targetEnergy; }
            if (affinitySlider != null) { affinitySlider.DOKill(); affinitySlider.value = targetAffinity; }
            if (xpSlider != null)
            {
                xpSlider.DOKill();
                xpSlider.minValue = 0f;
                xpSlider.maxValue = 1f;
                xpSlider.value = targetXp;
            }
        }
        else
        {
            if (hungerSlider != null) hungerSlider.DOValue(targetHunger, sliderAnimationDuration).SetEase(Ease.OutQuad);
            if (energySlider != null) energySlider.DOValue(targetEnergy, sliderAnimationDuration).SetEase(Ease.OutQuad);
            if (affinitySlider != null) affinitySlider.DOValue(targetAffinity, sliderAnimationDuration).SetEase(Ease.OutQuad);
            if (xpSlider != null)
            {
                xpSlider.minValue = 0f;
                xpSlider.maxValue = 1f;
                xpSlider.DOKill();
                xpSlider.DOValue(targetXp, sliderAnimationDuration).SetEase(Ease.OutQuad);
            }
        }

        if (levelLabel != null)
            UIUtils.SetText(levelLabel, $"Nv. {creature.Level}");
    }



    void SetFeedFeedback(string message)
    {
        if (feedFeedbackText == null) return;

        if (clearFeedbackCoroutine != null) StopCoroutine(clearFeedbackCoroutine);
        feedFeedbackText.text = message;

        if (!string.IsNullOrEmpty(message))
            clearFeedbackCoroutine = StartCoroutine(ClearFeedbackAfterDelay());
    }

    IEnumerator ClearFeedbackAfterDelay()
    {
        yield return new WaitForSeconds(feedFeedbackDuration);
        feedFeedbackText.text = "";
    }
}