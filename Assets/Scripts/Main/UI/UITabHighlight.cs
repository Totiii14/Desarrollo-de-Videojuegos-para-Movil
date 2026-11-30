using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

// Colorea el botón de una pestaña cuando su panel está abierto
public class UITabHighlight : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private UIPanel targetPanel;
    [Tooltip("Si está vacía usa la Image de este objeto")]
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
        targetPanel.OnPanelStateChanged += HandlePanelStateChanged;
        Apply(targetPanel.IsOpen, 0f);
    }

    void OnDisable()
    {
        targetPanel.OnPanelStateChanged -= HandlePanelStateChanged;
        targetImage.DOKill();
    }

    void Start() => Apply(targetPanel.IsOpen, 0f);

    void HandlePanelStateChanged(UIPanel panel, bool isOpen) => Apply(isOpen, fadeDuration);

    void Apply(bool isActive, float duration)
    {
        Color color = isActive ? activeColor : inactiveColor;
        targetImage.DOKill();

        if (duration > 0f) targetImage.DOColor(color, duration).SetUpdate(true);
        else targetImage.color = color;
    }
}
