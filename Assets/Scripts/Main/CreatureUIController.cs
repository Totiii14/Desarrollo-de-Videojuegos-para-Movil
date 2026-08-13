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
    [SerializeField] private float sliderAnimationDuration = 0.4f;

    void Start()
    {
        int foodButtonCount = Mathf.Min(foodTypes.Length, feedButtons.Length);
        for (int i = 0; i < foodButtonCount; i++)
        {
            int index = i; // Copia local para evitar problemas con closures
            feedButtons[index].onClick.AddListener(() => OnFeed(foodTypes[index]));
        }

        playButton.onClick.AddListener(OnPlayPressed);
        sleepButton.onClick.AddListener(OnSleepPressed);

        RefreshAllBars(true); // Inicialización instantánea
    }

    void OnFeed(FoodType food)
    {
        if (inventory == null)
        {
            Debug.LogError("[CreatureUIController] Falta asignar la referencia de 'inventory' en el Inspector.", this);
            SetFeedFeedback("Error interno: Inventario no vinculado.");
            return;
        }

        if (inventory.TryConsume(food))
        {
            creature.Feed(food);
            SetFeedFeedback("");
            RefreshAllBars(false);
        }
        else
        {
            SetFeedFeedback("No tenes esa comida, comprala en la Tienda.");
            if (feedFeedbackText != null) feedFeedbackText.transform.DOShakePosition(0.3f, 10f);
        }
    }

    void OnPlayPressed()
    {
        creature.Play();
        RefreshAllBars(false);
    }

    void OnSleepPressed()
    {
        creature.Sleep();
        RefreshAllBars(false);
    }

    /// <summary>
    /// Anima suavemente los sliders con DOTween sin necesidad de un Update().
    /// </summary>
    public void RefreshAllBars(bool instant)
    {
        if (creature == null) return;

        float targetHunger = creature.hunger / 100f;
        float targetEnergy = creature.energy / 100f;
        float targetAffinity = creature.affinity / 100f;
        float targetXp = creature.XpToNextLevel > 0 ? creature.Xp / creature.XpToNextLevel : 0f;

        if (instant)
        {
            if (hungerSlider != null) hungerSlider.value = targetHunger;
            if (energySlider != null) energySlider.value = targetEnergy;
            if (affinitySlider != null) affinitySlider.value = targetAffinity;
            if (xpSlider != null) xpSlider.value = targetXp;
        }
        else
        {
            if (hungerSlider != null) hungerSlider.DOValue(targetHunger, sliderAnimationDuration).SetEase(Ease.OutCubic);
            if (energySlider != null) energySlider.DOValue(targetEnergy, sliderAnimationDuration).SetEase(Ease.OutCubic);
            if (affinitySlider != null) affinitySlider.DOValue(targetAffinity, sliderAnimationDuration).SetEase(Ease.OutCubic);
            if (xpSlider != null) xpSlider.DOValue(targetXp, sliderAnimationDuration).SetEase(Ease.OutCubic);
        }

        UIUtils.SetText(levelLabel, "Nv. " + creature.Level);
    }

    void SetFeedFeedback(string message)
    {
        if (feedFeedbackText == null) return;

        if (clearFeedbackCoroutine != null)
            StopCoroutine(clearFeedbackCoroutine);

        feedFeedbackText.text = message;

        if (!string.IsNullOrEmpty(message))
            clearFeedbackCoroutine = StartCoroutine(ClearFeedbackAfterDelay());
    }

    IEnumerator ClearFeedbackAfterDelay()
    {
        yield return new WaitForSeconds(feedFeedbackDuration);
        feedFeedbackText.text = "";
    }

    void OnDisable()
    {
        // Blindaje estricto de DOTween en UI
        if (hungerSlider != null) hungerSlider.DOKill();
        if (energySlider != null) energySlider.DOKill();
        if (affinitySlider != null) affinitySlider.DOKill();
        if (xpSlider != null) xpSlider.DOKill();
    }
}