using UnityEngine;
using UnityEngine.UI;

public class CreatureUIController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Creature creature;

    [Header("UI - Sliders")]
    [SerializeField] private Slider hungerSlider;
    [SerializeField] private Slider energySlider;
    [SerializeField] private Slider affinitySlider;

    [Header("UI - Comida (Food Types[i] corresponde a Feed Buttons[i], tiene que tener mismo indice)")]
    [SerializeField] private FoodType[] foodTypes;
    [SerializeField] private Button[] feedButtons;

    [Header("UI - Otros botones")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button sleepButton;

    [Header("Animación de barras")]
    [SerializeField] private float sliderMoveSpeedPerSecond = 0.6f;

    void Start()
    {
        int foodButtonCount = Mathf.Min(foodTypes.Length, feedButtons.Length);
        for (int i = 0; i < foodButtonCount; i++)
        {
            FoodType food = foodTypes[i];
            feedButtons[i].onClick.AddListener(() => creature.Feed(food));
        }

        playButton.onClick.AddListener(creature.Play);
        sleepButton.onClick.AddListener(creature.Sleep);
    }

    void Update()
    {
        float step = sliderMoveSpeedPerSecond * Time.deltaTime;
        hungerSlider.value = Mathf.MoveTowards(hungerSlider.value, creature.hunger / 100f, step);
        energySlider.value = Mathf.MoveTowards(energySlider.value, creature.energy / 100f, step);
        affinitySlider.value = Mathf.MoveTowards(affinitySlider.value, creature.affinity / 100f, step);
    }
}
