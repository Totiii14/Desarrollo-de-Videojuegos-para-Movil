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

    [Header("Animación de barras y Sincronización")]
    [SerializeField] private float sliderAnimationDuration = 0.4f;
    [Tooltip("Cada cuánto tiempo (en segundos) la UI lee el estado interno de la criatura y actualiza las barras pasivas.")]
    [SerializeField] private float refreshInterval = 1f;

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

        RefreshAllBars(true); // Inicialización instantánea

        // Iniciamos el bucle de sincronización pasiva por intervalos (Eficiente y sin sobrecargar el Update)
        StartCoroutine(PassiveUIRefreshRoutine());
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
    /// Corrutina que refresca las barras pasivamente cada X segundos, evitando el costo de un Update de alta frecuencia.
    /// </summary>
    IEnumerator PassiveUIRefreshRoutine()
    {
        WaitForSeconds wait = new WaitForSeconds(refreshInterval);
        while (true)
        {
            yield return wait;
            RefreshAllBars(false); // Refresca de forma fluida con DOTween a medida que decaen las stats
        }
    }

    /// <summary>
    /// Anima suavemente los sliders con DOTween.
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
            // DOTween actualiza de forma fluida sin saturar el procesador
            if (hungerSlider != null && !Mathf.Approximately(hungerSlider.value, targetHunger))
                hungerSlider.DOValue(targetHunger, sliderAnimationDuration).SetEase(Ease.OutCubic);

            if (energySlider != null && !Mathf.Approximately(energySlider.value, targetEnergy))
                energySlider.DOValue(targetEnergy, sliderAnimationDuration).SetEase(Ease.OutCubic);

            if (affinitySlider != null && !Mathf.Approximately(affinitySlider.value, targetAffinity))
                affinitySlider.DOValue(targetAffinity, sliderAnimationDuration).SetEase(Ease.OutCubic);

            if (xpSlider != null && !Mathf.Approximately(xpSlider.value, targetXp))
                xpSlider.DOValue(targetXp, sliderAnimationDuration).SetEase(Ease.OutCubic);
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
        StopAllCoroutines();

        if (hungerSlider != null) hungerSlider.DOKill();
        if (energySlider != null) energySlider.DOKill();
        if (affinitySlider != null) affinitySlider.DOKill();
        if (xpSlider != null) xpSlider.DOKill();
    }
}