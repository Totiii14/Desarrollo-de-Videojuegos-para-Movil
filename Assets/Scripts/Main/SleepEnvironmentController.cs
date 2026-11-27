using System.Collections;
using UnityEngine;

// Ambiente según si la criatura duerme: luz, lámpara y bloqueo del carrusel.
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

    [Header("Lámpara Visual")]
    [SerializeField] private SpriteRenderer lampRenderer;
    [SerializeField] private Sprite lampOnSprite;
    [SerializeField] private Sprite lampOffSprite;
    [SerializeField] private GameObject lampLightGlow;

    private Coroutine lightTransitionRoutine;
    private bool lastAppliedSleepState;

    private void OnEnable()
    {
        if (creature != null)
            creature.OnCreatureStateChanged += HandleCreatureStateChanged;
    }

    private void OnDisable()
    {
        if (creature != null)
            creature.OnCreatureStateChanged -= HandleCreatureStateChanged;
    }

    private void Start()
    {
        if (creature == null) return;

        // Sincronización forzada en Start por si la criatura ya inicializó en Awake
        lastAppliedSleepState = creature.CaptureState().isSleeping;
        ApplyStateImmediate(lastAppliedSleepState);
    }

    // Solo reacciona cuando cambia el estado de sueño
    private void HandleCreatureStateChanged()
    {
        bool isSleeping = creature.CaptureState().isSleeping;
        if (isSleeping == lastAppliedSleepState) return;

        lastAppliedSleepState = isSleeping;
        ApplyState(isSleeping);
    }

    // Bloquea el carrusel mientras duerme y cambia lámpara y luz con transición
    private void ApplyState(bool isSleeping)
    {
        if (roomCarousel != null)
            roomCarousel.IsLocked = isSleeping;

        if (lampRenderer != null)
            lampRenderer.sprite = isSleeping ? lampOffSprite : lampOnSprite;

        if (lampLightGlow != null)
            lampLightGlow.SetActive(!isSleeping);

        if (directionalLight != null)
        {
            if (lightTransitionRoutine != null) StopCoroutine(lightTransitionRoutine);
            lightTransitionRoutine = StartCoroutine(TransitionLightRoutine(isSleeping));
        }
    }

    // Igual pero sin transición (al cargar la escena)
    private void ApplyStateImmediate(bool isSleeping)
    {
        if (roomCarousel != null)
            roomCarousel.IsLocked = isSleeping;

        if (lampRenderer != null)
            lampRenderer.sprite = isSleeping ? lampOffSprite : lampOnSprite;

        if (lampLightGlow != null)
            lampLightGlow.SetActive(!isSleeping);

        if (directionalLight != null)
        {
            directionalLight.intensity = isSleeping ? nightIntensity : dayIntensity;
            directionalLight.color = isSleeping ? nightColor : dayColor;
        }
    }

    // Interpola intensidad y color de la luz en transitionDuration segundos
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
        lightTransitionRoutine = null;
    }
}