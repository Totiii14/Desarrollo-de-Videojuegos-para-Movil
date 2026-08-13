using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CreatureUIController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Creature creature;
    [SerializeField] private FoodInventoryManager inventory;

    [Header("UI - Sliders")]
    [SerializeField] private Slider hungerSlider;
    [SerializeField] private Slider energySlider;
    [SerializeField] private Slider affinitySlider;

    [Header("UI - Comida (Food Types[i] corresponde a Feed Buttons[i], tiene que tener mismo indice)")]
    [SerializeField] private FoodType[] foodTypes;
    [SerializeField] private Button[] feedButtons;
    [SerializeField] private TMP_Text feedFeedbackText;
    [SerializeField] private float feedFeedbackDuration = 2.5f;

    Coroutine clearFeedbackCoroutine;

    [Header("UI - Otros botones")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button sleepButton;

    [Header("UI - Nivel (opcional)")]
    [SerializeField] private TMP_Text levelLabel;
    [SerializeField] private Slider xpSlider;

    [Header("Animación de barras")]
    [SerializeField] private float sliderMoveSpeedPerSecond = 0.6f;

    void Start()
    {
        int foodButtonCount = Mathf.Min(foodTypes.Length, feedButtons.Length);
        for (int i = 0; i < foodButtonCount; i++)
        {
            FoodType food = foodTypes[i];
            feedButtons[i].onClick.AddListener(() => OnFeed(food));
        }

        playButton.onClick.AddListener(creature.Play);
        sleepButton.onClick.AddListener(creature.Sleep);
    }

    void OnFeed(FoodType food)
    {
        if (inventory.TryConsume(food))
        {
            creature.Feed(food);
            SetFeedFeedback("");
        }
        else
        {
            SetFeedFeedback("No tenes esa comida, comprala en la Tienda.");
        }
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

    void Update()
    {
        float step = sliderMoveSpeedPerSecond * Time.deltaTime;
        hungerSlider.value = Mathf.MoveTowards(hungerSlider.value, creature.hunger / 100f, step);
        energySlider.value = Mathf.MoveTowards(energySlider.value, creature.energy / 100f, step);
        affinitySlider.value = Mathf.MoveTowards(affinitySlider.value, creature.affinity / 100f, step);

        UIUtils.SetText(levelLabel, "Nv. " + creature.Level);
        if (xpSlider != null) xpSlider.value = creature.Xp / creature.XpToNextLevel;
    }
}
