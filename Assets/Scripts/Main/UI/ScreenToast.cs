using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

// Mensaje flotante en pantalla con su propio Canvas: no depende de que ningún panel siga activo
public class ScreenToast : MonoBehaviour
{
    static ScreenToast instance;

    [Tooltip("El texto del mensaje: su posición, font, tamaño y color se editan en ese objeto")]
    [SerializeField] private TMP_Text label;

    void Awake()
    {
        if (instance != null && instance != this) return;
        instance = this;
        if (label != null) label.alpha = 0f;
    }

    // Muestra el mensaje, lo deja unos segundos y lo desvanece
    public static void Show(string message, float holdSeconds = 1.8f, float fadeSeconds = 0.6f)
    {
        // Usa el de la escena si hay; si no, el prefab Resources/ScreenToast; y si falta, uno por defecto
        if (instance == null) instance = FindAnyObjectByType<ScreenToast>(FindObjectsInactive.Include);
        if (instance == null) instance = LoadFromResources();
        if (instance == null || instance.label == null) instance = Create();

        instance.gameObject.SetActive(true);
        instance.Play(message, holdSeconds, fadeSeconds);
    }

    static ScreenToast LoadFromResources()
    {
        ScreenToast prefab = Resources.Load<ScreenToast>("ScreenToast");
        return prefab != null ? Instantiate(prefab) : null;
    }

    static ScreenToast Create()
    {
        GameObject root = new GameObject("ScreenToast");

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;

        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject textObject = new GameObject("Label", typeof(RectTransform));
        RectTransform rt = (RectTransform)textObject.transform;
        rt.SetParent(root.transform, false);
        rt.anchorMin = new Vector2(0f, 0.3f);
        rt.anchorMax = new Vector2(1f, 0.3f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(-80f, 140f);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = 56f;
        text.enableAutoSizing = true;
        text.fontSizeMin = 28f;
        text.fontSizeMax = 56f;
        text.fontStyle = FontStyles.Bold;
        text.color = new Color(0.85f, 0.2f, 0.2f);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.alpha = 0f;

        ScreenToast toast = root.AddComponent<ScreenToast>();
        toast.label = text;
        return toast;
    }

    void Play(string message, float holdSeconds, float fadeSeconds)
    {
        label.DOKill();
        label.transform.DOKill(true);

        label.text = message;
        label.alpha = 1f;
        label.transform.DOPunchScale(Vector3.one * 0.15f, 0.3f, 6);
        label.DOFade(0f, fadeSeconds).SetDelay(holdSeconds).SetEase(Ease.InQuad);
    }

    void OnDestroy()
    {
        if (label != null)
        {
            label.DOKill();
            label.transform.DOKill();
        }
        if (instance == this) instance = null;
    }
}
