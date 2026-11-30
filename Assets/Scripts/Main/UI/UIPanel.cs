using System;
using UnityEngine;
using DG.Tweening;

// Panel que se abre y cierra
[RequireComponent(typeof(CanvasGroup))]
public class UIPanel : MonoBehaviour
{
    [Header("Configuración")]
    [Tooltip("Si está marcado, mientras esté abierto no se puede cambiar de habitación")]
    [SerializeField] private bool blocksCarouselInput = true;
    [SerializeField] private bool startOpen = false;

    [Header("Animación")]
    [SerializeField] private float animationDuration = 0.25f;

    private CanvasGroup canvasGroup;

    public bool IsOpen { get; private set; }

    public event Action<UIPanel, bool> OnPanelStateChanged;

    private CanvasGroup Group => canvasGroup != null ? canvasGroup : canvasGroup = GetComponent<CanvasGroup>();

    void Awake()
    {
        if (startOpen) SetImmediate(true);
        else if (!IsOpen) SetImmediate(false);
    }

    void Start()
    {
        if (blocksCarouselInput && UIManager.Instance != null)
            UIManager.Instance.RegisterPanel(this);
    }

    void OnDestroy()
    {
        if (blocksCarouselInput && UIManager.Instance != null)
            UIManager.Instance.UnregisterPanel(this);
        if (canvasGroup != null) canvasGroup.DOKill();
    }

    public void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;

        gameObject.SetActive(true);
        Group.DOKill();
        Group.interactable = true;
        Group.blocksRaycasts = true;
        Group.DOFade(1f, animationDuration).SetEase(Ease.OutQuad);

        OnPanelStateChanged?.Invoke(this, true);
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;

        Group.DOKill();
        Group.interactable = false;
        Group.blocksRaycasts = false;
        Group.DOFade(0f, animationDuration).SetEase(Ease.InQuad).OnComplete(() => gameObject.SetActive(false));

        OnPanelStateChanged?.Invoke(this, false);
    }

    // Abre o cierra sin animación
    private void SetImmediate(bool open)
    {
        IsOpen = open;
        Group.alpha = open ? 1f : 0f;
        Group.interactable = open;
        Group.blocksRaycasts = open;
        gameObject.SetActive(open);
    }
}
