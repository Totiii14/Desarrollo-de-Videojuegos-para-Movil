using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

/// <summary>
/// Muestra flechas "<" y ">" a los costados de la pantalla cuando el jugador
/// no toca nada durante unos segundos, como ayuda de que puede deslizar entre habitaciones.
/// Ponelo en un objeto dentro del Canvas principal (idealmente un RectTransform que ocupe toda la pantalla).
/// Si no asignás flechas, las crea solas como textos TMP.
/// </summary>
public class IdleSwipeHint : MonoBehaviour
{
    [Header("Referencias (opcionales)")]
    [Tooltip("Si están vacías se crean automáticamente como texto TMP.")]
    [SerializeField] private RectTransform leftArrow;
    [SerializeField] private RectTransform rightArrow;
    [Tooltip("Si está asignado, no se muestran las flechas mientras el carrusel esté bloqueado.")]
    [SerializeField] private RoomCarouselController roomCarousel;

    [Header("Tiempos")]
    [SerializeField] private float idleDelay = 3f;
    [SerializeField] private float fadeInDuration = 0.4f;
    [SerializeField] private float fadeOutDuration = 0.15f;
    [Tooltip("Segundos que tarda un ciclo completo de titileo.")]
    [SerializeField] private float blinkPeriod = 1.4f;
    [SerializeField, Range(0f, 1f)] private float blinkMinAlpha = 0.25f;
    [SerializeField, Range(0f, 1f)] private float blinkMaxAlpha = 0.9f;

    [Header("Flechas autogeneradas")]
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Color arrowColor = new Color(1f, 0.93f, 0.82f, 1f);
    [SerializeField] private float fontSize = 90f;
    [SerializeField] private float edgePadding = 30f;
    [Tooltip("Altura relativa de la pantalla (0 = abajo, 1 = arriba).")]
    [SerializeField, Range(0f, 1f)] private float verticalAnchor = 0.5f;

    private CanvasGroup leftGroup;
    private CanvasGroup rightGroup;
    private float idleTimer;
    private float visibility;   // 0..1, fade general
    private float blinkTime;

    private void Awake()
    {
        if (leftArrow == null) leftArrow = CreateArrow("IdleHint_Left", "<", isLeft: true);
        if (rightArrow == null) rightArrow = CreateArrow("IdleHint_Right", ">", isLeft: false);

        leftGroup = GetOrAddGroup(leftArrow);
        rightGroup = GetOrAddGroup(rightArrow);
        ApplyAlpha(0f);
    }

    private void OnEnable()
    {
        idleTimer = 0f;
        visibility = 0f;
        ApplyAlpha(0f);
    }

    // Cuenta el tiempo sin tocar y, pasado idleDelay, hace aparecer y titilar las flechas.
    // Usa tiempo sin escala para que funcione aunque el juego esté pausado.
    private void Update()
    {
        bool canShow = !UIManager.IsUIBlocking && (roomCarousel == null || !roomCarousel.IsLocked);

        if (HasPointerInput() || !canShow)
            idleTimer = 0f;
        else
            idleTimer += Time.unscaledDeltaTime;

        bool shouldShow = idleTimer >= idleDelay;

        float target = shouldShow ? 1f : 0f;
        float duration = shouldShow ? fadeInDuration : fadeOutDuration;
        visibility = Mathf.MoveTowards(visibility, target, Time.unscaledDeltaTime / Mathf.Max(duration, 0.0001f));

        if (visibility > 0f)
        {
            blinkTime += Time.unscaledDeltaTime;
            float wave = 0.5f - 0.5f * Mathf.Cos(blinkTime * Mathf.PI * 2f / Mathf.Max(blinkPeriod, 0.01f));
            ApplyAlpha(visibility * Mathf.Lerp(blinkMinAlpha, blinkMaxAlpha, wave));
        }
        else
        {
            blinkTime = 0f;
            ApplyAlpha(0f);
        }
    }

    // ¿El jugador está tocando la pantalla, haciendo clic o apretando una tecla?
    private static bool HasPointerInput()
    {
        Pointer pointer = Pointer.current;
        if (pointer != null && pointer.press.isPressed) return true;

        Touchscreen touch = Touchscreen.current;
        if (touch != null && touch.primaryTouch.press.isPressed) return true;

        Keyboard keyboard = Keyboard.current;
        return keyboard != null && keyboard.anyKey.isPressed;
    }

    private void ApplyAlpha(float alpha)
    {
        if (leftGroup != null) leftGroup.alpha = alpha;
        if (rightGroup != null) rightGroup.alpha = alpha;
    }

    // CanvasGroup para manejar la transparencia. No bloquea raycasts: las flechas no le roban el swipe al carrusel.
    private static CanvasGroup GetOrAddGroup(RectTransform target)
    {
        if (target == null) return null;
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        if (group == null) group = target.gameObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        return group;
    }

    // Crea una flecha de texto TMP anclada al borde izquierdo o derecho de la pantalla
    private RectTransform CreateArrow(string objectName, string glyph, bool isLeft)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = gameObject.layer;

        RectTransform rt = (RectTransform)go.transform;
        rt.SetParent(transform, false);

        float x = isLeft ? 0f : 1f;
        rt.anchorMin = rt.anchorMax = new Vector2(x, verticalAnchor);
        rt.pivot = new Vector2(x, 0.5f);
        rt.anchoredPosition = new Vector2(isLeft ? edgePadding : -edgePadding, 0f);
        rt.sizeDelta = new Vector2(fontSize, fontSize * 1.4f);

        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = glyph;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.color = arrowColor;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        return rt;
    }
}
