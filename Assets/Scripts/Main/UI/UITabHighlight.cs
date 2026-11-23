using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

// Marca un botón de pestaña según si su panel está abierto.
// Se pone en el botón (por ejemplo "Food" o "Cosmetic" de la tienda) y se le asigna el panel que abre.
public class UITabHighlight : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("Panel que representa esta pestaña.")]
    [SerializeField] private UIPanel targetPanel;
    [Tooltip("Imagen a colorear. Si está vacía usa la Image de este objeto.")]
    [SerializeField] private Image targetImage;

    [Header("Colores")]
    [SerializeField] private Color activeColor = new Color(1f, 0.82f, 0.3f, 1f);
    [SerializeField] private Color inactiveColor = Color.white;
    [SerializeField] private float fadeDuration = 0.15f;

    void Awake()
    {
        if (targetImage == null) targetImage = GetComponent<Image>();
    }

    void OnEnable()
    {
        if (targetPanel != null) targetPanel.OnPanelStateChanged += HandlePanelStateChanged;
        ApplyImmediate();
    }

    void OnDisable()
    {
        if (targetPanel != null) targetPanel.OnPanelStateChanged -= HandlePanelStateChanged;
        if (targetImage != null) targetImage.DOKill();
    }

    // El panel decide si arranca abierto en su Awake: en Start ya está resuelto
    void Start() => ApplyImmediate();

    void HandlePanelStateChanged(UIPanel panel, bool isOpen) => Apply(isOpen, fadeDuration);

    void ApplyImmediate() => Apply(targetPanel != null && targetPanel.IsOpen, 0f);

    void Apply(bool isActive, float duration)
    {
        if (targetImage == null) return;

        Color color = isActive ? activeColor : inactiveColor;
        targetImage.DOKill();

        if (duration > 0f) targetImage.DOColor(color, duration).SetUpdate(true);
        else targetImage.color = color;
    }
}
