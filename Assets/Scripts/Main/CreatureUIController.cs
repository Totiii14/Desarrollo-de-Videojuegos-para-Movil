using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class CreatureUIController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Creature creature;
    [SerializeField] private FoodInventoryManager inventory;

    [Header("UI - Sliders")]
    [SerializeField] private Slider hungerSlider;
    [SerializeField] private Slider energySlider;
    [SerializeField] private Slider affinitySlider;

    [Header("UI - Comida")]
    [SerializeField] private FoodType[] foodTypes;
    [SerializeField] private Button[] feedButtons;
    [SerializeField] private TMP_Text feedFeedbackText;
    [SerializeField] private float feedFeedbackDuration = 2.5f;

    Coroutine clearFeedbackCoroutine;

    [Header("UI - Otros botones")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button sleepButton;

    [Header("UI - Nivel")]
    [SerializeField] private TMP_Text levelLabel;
    [SerializeField] private Slider xpSlider;

    [Header("Animación de barras")]
    [SerializeField] private float sliderAnimationDuration = 0.3f;
    [SerializeField] private float refreshInterval = 1f;

    void OnEnable()
    {
        if (creature != null)
            creature.OnCreatureStateChanged += HandleStateChangedImmediate;
    }

    void OnDisable()
    {
        if (creature != null)
            creature.OnCreatureStateChanged -= HandleStateChangedImmediate;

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

        float targetHunger = creature.hunger / 100f;
        float targetEnergy = creature.energy / 100f;
        float targetAffinity = creature.affinity / 100f;
        float targetXp = creature.XpToNextLevel > 0 ? creature.Xp / creature.XpToNextLevel : 0f;

        // Se detienen las animaciones previas obligatoriamente en AMBOS casos
        if (hungerSlider != null) hungerSlider.DOKill();
        if (energySlider != null) energySlider.DOKill();
        if (affinitySlider != null) affinitySlider.DOKill();
        if (xpSlider != null) xpSlider.DOKill();

        if (instant)
        {
            if (hungerSlider != null) hungerSlider.value = targetHunger;
            if (energySlider != null) energySlider.value = targetEnergy;
            if (affinitySlider != null) affinitySlider.value = targetAffinity;
            if (xpSlider != null) xpSlider.value = targetXp;
        }
        else
        {
            if (hungerSlider != null && !Mathf.Approximately(hungerSlider.value, targetHunger))
                hungerSlider.DOValue(targetHunger, sliderAnimationDuration).SetEase(Ease.OutQuad);

            if (energySlider != null && !Mathf.Approximately(energySlider.value, targetEnergy))
                energySlider.DOValue(targetEnergy, sliderAnimationDuration).SetEase(Ease.OutQuad);

            if (affinitySlider != null && !Mathf.Approximately(affinitySlider.value, targetAffinity))
                affinitySlider.DOValue(targetAffinity, sliderAnimationDuration).SetEase(Ease.OutQuad);

            if (xpSlider != null && !Mathf.Approximately(xpSlider.value, targetXp))
                xpSlider.DOValue(targetXp, sliderAnimationDuration).SetEase(Ease.OutQuad);
        }

        UIUtils.SetText(levelLabel, "Nv. " + creature.Level);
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