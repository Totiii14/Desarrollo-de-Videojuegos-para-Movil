using UnityEngine;
using TMPro;
using DG.Tweening;

// Cartelito "New pet unlocked!" que aparece en pantalla al ganar una mascota
// y se desvanece solo. Va en el Canvas principal (siempre activo), así se ve en cualquier habitación.
// Si no se le asigna un texto, lo crea solo con la misma fuente que el resto de la UI.
public class NewPetToast : MonoBehaviour
{
    [SerializeField] private CreatureCollectionManager collection;
    [SerializeField] private TMP_Text label;
    [SerializeField] private float displayDuration = 2f;
    [SerializeField] private float fadeDuration = 0.3f;
    [Tooltip("Altura del cartel respecto del centro de la pantalla (positivo = más arriba)")]
    [SerializeField] private float heightFromCenter = 300f;

    void Awake()
    {
        if (label == null) label = CreateLabel();
        label.gameObject.SetActive(false);
    }

    void OnEnable() => collection.OnCreatureUnlocked += HandleCreatureUnlocked;
    void OnDisable() => collection.OnCreatureUnlocked -= HandleCreatureUnlocked;

    void OnDestroy()
    {
        if (label != null) DOTween.Kill(label);
    }

    // Aparece con un fundido, se queda un rato y se va
    void HandleCreatureUnlocked(int index)
    {
        DOTween.Kill(label);
        label.text = "New pet unlocked!";
        label.alpha = 0f;
        label.transform.SetAsLastSibling();
        label.gameObject.SetActive(true);

        DOTween.Sequence().SetTarget(label)
            .Append(DOTween.To(() => label.alpha, a => label.alpha = a, 1f, fadeDuration))
            .AppendInterval(displayDuration)
            .Append(DOTween.To(() => label.alpha, a => label.alpha = a, 0f, fadeDuration))
            .OnComplete(() => label.gameObject.SetActive(false));
    }

    // Crea el texto en el centro de la pantalla (un poco más arriba), copiando la fuente de algún texto del Canvas
    TMP_Text CreateLabel()
    {
        TMP_Text fontSource = GetComponentInChildren<TMP_Text>(true);

        GameObject go = new GameObject("NewPetToast", typeof(RectTransform));
        go.transform.SetParent(transform, false);

        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, heightFromCenter);
        rect.sizeDelta = new Vector2(900f, 150f);

        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        if (fontSource != null) text.font = fontSource.font;
        text.fontSize = 64f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        return text;
    }
}
