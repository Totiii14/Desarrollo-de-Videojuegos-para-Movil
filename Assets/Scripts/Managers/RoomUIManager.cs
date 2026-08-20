using UnityEngine;
using DG.Tweening;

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
        // Forzamos el estado visual inicial sin animación
        if (carousel != null)
        {
            ApplyRoomInstant(carousel.CurrentRoom);
        }
    }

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
                // Encender panel actual con Fade In interactivo
                panel.canvasGroup.gameObject.SetActive(true);
                panel.canvasGroup.DOFade(1f, fadeDuration).OnComplete(() =>
                {
                    panel.canvasGroup.interactable = true;
                    panel.canvasGroup.blocksRaycasts = true;
                });
            }
            else if (panel.canvasGroup.gameObject.activeSelf)
            {
                // Apagar panel anterior con Fade Out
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

    private void OnDestroy()
    {
        for (int i = 0; i < roomPanels.Length; i++)
        {
            if (roomPanels[i].canvasGroup != null)
                roomPanels[i].canvasGroup.DOKill();
        }
    }
}