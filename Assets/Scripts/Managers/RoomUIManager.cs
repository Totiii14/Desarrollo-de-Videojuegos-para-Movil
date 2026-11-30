using UnityEngine;
using DG.Tweening;

// Actualiza UI de la habitación actual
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

    [Header("Transición")]
    [SerializeField] private float fadeDuration = 0.25f;

    private int lastActiveIndex = -1;

    private void OnEnable() => carousel.OnRoomChanged += HandleRoomChanged;
    private void OnDisable() => carousel.OnRoomChanged -= HandleRoomChanged;

    private void Start() => ShowRoom(carousel.CurrentRoom, immediate: true);

    private void HandleRoomChanged(int newRoomIndex)
    {
        if (newRoomIndex != lastActiveIndex)
            ShowRoom(newRoomIndex, immediate: false);
    }

    // Enciende el panel de la habitación y apaga los demás
    private void ShowRoom(int roomIndex, bool immediate)
    {
        foreach (RoomPanel panel in roomPanels)
        {
            CanvasGroup group = panel.canvasGroup;
            if (group == null) continue;

            group.DOKill();
            bool isCurrent = panel.roomIndex == roomIndex;

            if (immediate)
            {
                group.alpha = isCurrent ? 1f : 0f;
                group.interactable = isCurrent;
                group.blocksRaycasts = isCurrent;
                group.gameObject.SetActive(isCurrent);
            }
            else if (isCurrent)
            {
                group.gameObject.SetActive(true);
                group.DOFade(1f, fadeDuration).OnComplete(() =>
                {
                    group.interactable = true;
                    group.blocksRaycasts = true;
                });
            }
            else if (group.gameObject.activeSelf)
            {
                group.interactable = false;
                group.blocksRaycasts = false;
                group.DOFade(0f, fadeDuration).OnComplete(() => group.gameObject.SetActive(false));
            }
        }

        lastActiveIndex = roomIndex;
    }

    private void OnDestroy()
    {
        foreach (RoomPanel panel in roomPanels)
            if (panel.canvasGroup != null) panel.canvasGroup.DOKill();
    }
}
