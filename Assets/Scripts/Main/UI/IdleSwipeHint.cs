using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

// Si el jugador no toca nada por unos segundos, muestra flechas titilando
public class IdleSwipeHint : MonoBehaviour
{
    [Tooltip("No muestra las flechas mientras el carrusel esté bloqueado")]
    [SerializeField] private RoomCarouselController roomCarousel;

    [Header("Tiempos")]
    [SerializeField] private float idleDelay = 3f;
    [SerializeField] private float fadeInDuration = 0.4f;
    [SerializeField] private float fadeOutDuration = 0.15f;
    [SerializeField] private float blinkPeriod = 1.4f;
    [SerializeField, Range(0f, 1f)] private float blinkMinAlpha = 0.25f;
    [SerializeField, Range(0f, 1f)] private float blinkMaxAlpha = 0.9f;

    [Header("Flechas")]
    [SerializeField] private Color arrowColor = new Color(1f, 0.93f, 0.82f, 1f);
    [SerializeField] private float fontSize = 90f;
    [SerializeField] private float edgePadding = 30f;
    [Tooltip("Altura en pantalla (0 = abajo, 1 = arriba)")]
    [SerializeField, Range(0f, 1f)] private float verticalAnchor = 0.5f;

    private CanvasGroup leftGroup;
    private CanvasGroup rightGroup;
    private float idleTimer;
    private float visibility;
    private float blinkTime;

    private void Awake()
    {
        leftGroup = CreateArrow("IdleHint_Left", "<", isLeft: true);
        rightGroup = CreateArrow("IdleHint_Right", ">", isLeft: false);
        ApplyAlpha(0f);
    }

    private void OnEnable()
    {
        idleTimer = 0f;
        visibility = 0f;
        ApplyAlpha(0f);
    }

    // Cuenta el tiempo sin tocar y hace aparecer las flechas
    private void Update()
    {
        bool canShow = !UIManager.IsUIBlocking && (roomCarousel == null || !roomCarousel.IsLocked);
        idleTimer = HasInput() || !canShow ? 0f : idleTimer + Time.unscaledDeltaTime;

        bool shouldShow = idleTimer >= idleDelay;
        float duration = shouldShow ? fadeInDuration : fadeOutDuration;
        visibility = Mathf.MoveTowards(visibility, shouldShow ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(duration, 0.0001f));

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

    private static bool HasInput()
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
        leftGroup.alpha = alpha;
        rightGroup.alpha = alpha;
    }

    // Crea flechas, no bloquea toques
    private CanvasGroup CreateArrow(string objectName, string glyph, bool isLeft)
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
        text.text = glyph;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.color = arrowColor;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        CanvasGroup group = go.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        return group;
    }
}
