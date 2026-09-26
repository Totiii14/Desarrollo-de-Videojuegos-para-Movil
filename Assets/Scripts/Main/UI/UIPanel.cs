using UnityEngine;
using DG.Tweening;
using System;
using System.Collections;

[RequireComponent(typeof(CanvasGroup))]
public class UIPanel : MonoBehaviour
{
    [Header("Configuración")]
    [Tooltip("Si está marcado, registrará este elemento en UIManager para bloquear el carrusel de habitaciones")]
    public bool blocksCarouselInput = true;

    [Tooltip("¿Empieza visible en pantalla?")]
    public bool startOpen = false;

    [Header("Animación")]
    public float animationDuration = 0.25f;

    [Header("Cierre Automático (Opcional)")]
    [Tooltip("Si es mayor a 0, se cerrará solo tras X segundos")]
    public float autoCloseDelay = 0f;

    private CanvasGroup canvasGroup;
    private Coroutine autoCloseCoroutine;
    private bool isInitialized = false;

    public bool IsOpen { get; private set; }

    public event Action<UIPanel, bool> OnPanelStateChanged;

    private void EnsureInitialized()
    {
        if (isInitialized) return;

        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();

        isInitialized = true;
    }

    void Awake()
    {
        EnsureInitialized();

        if (startOpen)
        {
            OpenImmediate();
        }
        else
        {
            // Solo forzamos el cierre si no fue abierto previamente por un botón
            if (!IsOpen)
            {
                CloseImmediate();
            }
        }
    }

    void Start()
    {
        if (UIManager.Instance != null && blocksCarouselInput)
        {
            UIManager.Instance.RegisterPanel(this);
        }
    }

    void OnDestroy()
    {
        if (UIManager.Instance != null && blocksCarouselInput)
        {
            UIManager.Instance.UnregisterPanel(this);
        }
        if (canvasGroup != null) canvasGroup.DOKill();
    }

    public void Toggle()
    {
        EnsureInitialized();
        if (IsOpen) Close();
        else Open();
    }

    public void Open()
    {
        EnsureInitialized();

        if (IsOpen) return;
        IsOpen = true;

        if (autoCloseCoroutine != null) StopCoroutine(autoCloseCoroutine);

        // Activamos el GameObject ANTES de animar
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        canvasGroup.DOKill();
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
        canvasGroup.DOFade(1f, animationDuration).SetEase(Ease.OutQuad);

        OnPanelStateChanged?.Invoke(this, true);

        if (autoCloseDelay > 0f)
        {
            autoCloseCoroutine = StartCoroutine(AutoCloseRoutine());
        }
    }

    public void Close()
    {
        EnsureInitialized();

        if (!IsOpen) return;
        IsOpen = false;

        if (autoCloseCoroutine != null) StopCoroutine(autoCloseCoroutine);

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        canvasGroup.DOKill();
        canvasGroup.DOFade(0f, animationDuration).SetEase(Ease.InQuad).OnComplete(() =>
        {
            gameObject.SetActive(false);
        });

        OnPanelStateChanged?.Invoke(this, false);
    }

    private IEnumerator AutoCloseRoutine()
    {
        yield return new WaitForSeconds(autoCloseDelay);
        Close();
    }

    public void OpenImmediate()
    {
        EnsureInitialized();
        IsOpen = true;
        gameObject.SetActive(true);
        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;
    }

    public void CloseImmediate()
    {
        EnsureInitialized();
        IsOpen = false;
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
        gameObject.SetActive(false);
    }
}