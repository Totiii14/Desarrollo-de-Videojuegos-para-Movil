using UnityEngine;
using DG.Tweening;

// Muestra el panel de UI de la habitación actual y esconde los demás.
// Escucha el evento OnRoomChanged de RoomCarouselController.
public class RoomUIManager : MonoBehaviour
{
    [System.Serializable]
    public struct RoomPanel
    {
        public int roomIndex;
        public CanvasGroup canvasGroup;
    }

    [Header("Referencias")]
    [SerializeField] private RoomCarouselController carousel;
    [SerializeField] private RoomPanel[] roomPanels;

    [Header("Configuración de Transición")]
    [SerializeField] private float fadeDuration = 0.25f;

    private int lastActiveIndex = -1;

    private void Awake()
    {
        if (carousel == null)
            carousel = FindFirstObjectByType<RoomCarouselController>();
    }

    // Suscripción al evento del carrusel (se desuscribe en OnDisable)
    private void OnEnable()
    {
        if (carousel != null)
            carousel.OnRoomChanged += HandleRoomChanged;
    }

    private void OnDisable()
    {
        if (carousel != null)
            carousel.OnRoomChanged -= HandleRoomChanged;
    }

    private void Start()
    {
        if (carousel != null)
        {
            ApplyRoomInstant(carousel.CurrentRoom);
        }
    }

    // Al cambiar de habitación: fade in del panel nuevo y fade out de los demás
    private void HandleRoomChanged(int newRoomIndex)
    {
        if (newRoomIndex == lastActiveIndex) return;

        for (int i = 0; i < roomPanels.Length; i++)
        {
            RoomPanel panel = roomPanels[i];
            if (panel.canvasGroup == null) continue;

            panel.canvasGroup.DOKill();

            if (panel.roomIndex == newRoomIndex)
            {
                // Encender panel
                panel.canvasGroup.gameObject.SetActive(true);
                panel.canvasGroup.DOFade(1f, fadeDuration).OnComplete(() =>
                {
                    panel.canvasGroup.interactable = true;
                    panel.canvasGroup.blocksRaycasts = true;
                });
            }
            else if (panel.canvasGroup.gameObject.activeSelf)
            {
                // Apagar panel
                panel.canvasGroup.interactable = false;
                panel.canvasGroup.blocksRaycasts = false;
                panel.canvasGroup.DOFade(0f, fadeDuration).OnComplete(() =>
                {
                    panel.canvasGroup.gameObject.SetActive(false);
                });
            }
        }

        lastActiveIndex = newRoomIndex;
    }

    // Igual que HandleRoomChanged pero sin animación (se usa al arrancar)
    private void ApplyRoomInstant(int activeIndex)
    {
        for (int i = 0; i < roomPanels.Length; i++)
        {
            RoomPanel panel = roomPanels[i];
            if (panel.canvasGroup == null) continue;

            panel.canvasGroup.DOKill();
            bool isCurrent = panel.roomIndex == activeIndex;

            panel.canvasGroup.alpha = isCurrent ? 1f : 0f;
            panel.canvasGroup.interactable = isCurrent;
            panel.canvasGroup.blocksRaycasts = isCurrent;
            panel.canvasGroup.gameObject.SetActive(isCurrent);
        }

        lastActiveIndex = activeIndex;
    }

    // Corta los tweens pendientes para que DOTween no anime objetos destruidos
    private void OnDestroy()
    {
        for (int i = 0; i < roomPanels.Length; i++)
        {
            if (roomPanels[i].canvasGroup != null)
                roomPanels[i].canvasGroup.DOKill();
        }
    }
}