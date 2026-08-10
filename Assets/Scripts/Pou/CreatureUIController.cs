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

    [Header("UI - Botones")]
    [SerializeField] private Button feedButton;
    [SerializeField] private Button playButton;
    [SerializeField] private Button sleepButton;

    [Header("Animación de barras")]
    [SerializeField] private float sliderMoveSpeedPerSecond = 0.6f;

    void Start()
    {
        feedButton.onClick.AddListener(creature.Feed);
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
