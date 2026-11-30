using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

// Barras de stats, nivel y XP de la mascota, y los botones de jugar y dormir
public class CreatureUIController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Creature creature;

    [Header("UI - Sliders")]
    [SerializeField] private Slider hungerSlider;
    [SerializeField] private Slider energySlider;
    [SerializeField] private Slider affinitySlider;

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

        if (xpSlider != null)
        {
            xpSlider.minValue = 0f;
            xpSlider.maxValue = 1f;
        }
    }

    // Fondo del ícono apagado, relleno a color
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
        creature.OnCreatureStateChanged += HandleStateChanged;
        if (PlayerProgressionManager.Instance != null)
            PlayerProgressionManager.Instance.OnProgressChanged += HandleStateChanged;

        RefreshAllBars(instant: true);
    }

    void OnDisable()
    {
        creature.OnCreatureStateChanged -= HandleStateChanged;
        if (PlayerProgressionManager.Instance != null)
            PlayerProgressionManager.Instance.OnProgressChanged -= HandleStateChanged;

        StopAllCoroutines();

        if (hungerSlider != null) hungerSlider.DOKill();
        if (energySlider != null) energySlider.DOKill();
        if (affinitySlider != null) affinitySlider.DOKill();
        if (xpSlider != null) xpSlider.DOKill();
    }

    void Start()
    {
        if (playButton != null) playButton.onClick.AddListener(creature.Play);
        if (sleepButton != null) sleepButton.onClick.AddListener(creature.Sleep);

        RefreshAllBars(instant: true);
        StartCoroutine(PassiveUIRefreshRoutine());
    }

    void HandleStateChanged() => RefreshAllBars(instant: false);

    // Refresco periódico para que se vea el desgaste
    IEnumerator PassiveUIRefreshRoutine()
    {
        WaitForSeconds wait = new WaitForSeconds(refreshInterval);
        while (true)
        {
            yield return wait;
            RefreshAllBars(instant: false);
        }
    }

    void RefreshAllBars(bool instant)
    {
        float targetXp = creature.XpToNextLevel > 0f ? Mathf.Clamp01(creature.Xp / creature.XpToNextLevel) : 0f;

        SetSlider(hungerSlider, creature.hunger / 100f, instant);
        SetSlider(energySlider, creature.energy / 100f, instant);
        SetSlider(affinitySlider, creature.affinity / 100f, instant);
        SetSlider(xpSlider, targetXp, instant);

        if (levelLabel != null)
            UIUtils.SetText(levelLabel, $"Lv. {creature.Level}");
    }

    void SetSlider(Slider slider, float value, bool instant)
    {
        if (slider == null) return;

        value = Mathf.Clamp01(value);
        slider.DOKill();
        if (instant) slider.value = value;
        else slider.DOValue(value, sliderAnimationDuration).SetEase(Ease.OutQuad);
    }
}
