using System.Collections;
using UnityEngine;

// El ambiente cuando la mascota duerme: baja la luz a modo "noche"
// y bloquea el cambio de habitación hasta que se despierte.
[DisallowMultipleComponent]
public class SleepEnvironmentController : MonoBehaviour
{
    [Header("Dependencias")]
    [SerializeField] private Creature creature;
    [SerializeField] private RoomCarouselController roomCarousel;

    [Header("Iluminación")]
    [SerializeField] private Light directionalLight;
    [SerializeField] private float dayIntensity = 1f;
    [SerializeField] private float nightIntensity = 0.15f;
    [SerializeField] private Color dayColor = Color.white;
    [SerializeField] private Color nightColor = new Color(0.35f, 0.45f, 0.75f);
    [SerializeField] private float transitionDuration = 0.8f;

    private Coroutine lightRoutine;
    private bool lastSleepState;

    private void OnEnable() => creature.OnCreatureStateChanged += HandleCreatureStateChanged;
    private void OnDisable() => creature.OnCreatureStateChanged -= HandleCreatureStateChanged;

    // Arranca con el estado actual, sin transición
    private void Start()
    {
        lastSleepState = creature.IsSleeping;
        ApplyState(lastSleepState, immediate: true);
    }

    // La mascota avisa por cualquier cambio: solo reacciona si cambió el sueño
    private void HandleCreatureStateChanged()
    {
        if (creature.IsSleeping == lastSleepState) return;

        lastSleepState = creature.IsSleeping;
        ApplyState(lastSleepState, immediate: false);
    }

    // Bloquea o libera el carrusel y cambia la luz (de golpe o con transición)
    private void ApplyState(bool isSleeping, bool immediate)
    {
        roomCarousel.IsLocked = isSleeping;

        if (directionalLight == null) return;

        if (lightRoutine != null) StopCoroutine(lightRoutine);

        if (immediate)
        {
            directionalLight.intensity = isSleeping ? nightIntensity : dayIntensity;
            directionalLight.color = isSleeping ? nightColor : dayColor;
        }
        else
        {
            lightRoutine = StartCoroutine(TransitionLightRoutine(isSleeping));
        }
    }

    // Pasa la intensidad y el color de la luz al de día o noche en transitionDuration segundos
    private IEnumerator TransitionLightRoutine(bool isSleeping)
    {
        float startIntensity = directionalLight.intensity;
        Color startColor = directionalLight.color;
        float targetIntensity = isSleeping ? nightIntensity : dayIntensity;
        Color targetColor = isSleeping ? nightColor : dayColor;

        float elapsed = 0f;
        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, elapsed / transitionDuration);
            directionalLight.intensity = Mathf.Lerp(startIntensity, targetIntensity, t);
            directionalLight.color = Color.Lerp(startColor, targetColor, t);
            yield return null;
        }

        directionalLight.intensity = targetIntensity;
        directionalLight.color = targetColor;
        lightRoutine = null;
    }
}
