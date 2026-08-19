using System;
using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;

public class MemoryCardTapHandler : MonoBehaviour
{
    [Header("Visual")]
    [SerializeField] private SpriteRenderer iconRenderer;
    [SerializeField] private GameObject faceDownOverlay;

    [Header("Detección de toque")]
    [SerializeField] private float hitRadius = 0.6f;

    [Header("Feedback")]
    [SerializeField] private float flipDuration = 0.25f;
    [SerializeField] private Color matchedTint = new Color(1f, 1f, 1f, 0.6f);
    [SerializeField] private float matchPunchScale = 0.2f;
    [SerializeField] private float mismatchShakeStrength = 0.15f;
    [SerializeField] private float mismatchShakeDuration = 0.3f;

    public event Action<MemoryCardTapHandler> OnCardTapped;

    private Sprite icon;
    private Camera cachedCam;
    private Vector3 baseScale;
    private bool isInteractable = true;

    public Sprite Icon => icon;
    public bool IsFaceUp { get; private set; }
    public bool IsMatched { get; private set; }

    private Camera ActiveCam
    {
        get
        {
            if (cachedCam == null || !cachedCam.gameObject.activeInHierarchy)
                cachedCam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
            return cachedCam;
        }
    }

    public void Setup(Sprite assignedIcon)
    {
        icon = assignedIcon;
        IsMatched = false;
        IsFaceUp = false;
        isInteractable = true;
        baseScale = transform.localScale;

        transform.DOKill();
        transform.localScale = baseScale;

        if (iconRenderer != null)
        {
            iconRenderer.DOKill();
            iconRenderer.sprite = icon;
            iconRenderer.color = Color.white;
        }

        ApplyFaceState(false);
    }

    public void SetFaceUp(bool faceUp)
    {
        if (IsFaceUp == faceUp) return;
        IsFaceUp = faceUp;

        transform.DOKill();
        Sequence flip = DOTween.Sequence();
        flip.Append(transform.DOScaleX(0f, flipDuration * 0.5f).SetEase(Ease.InQuad));
        flip.AppendCallback(() => ApplyFaceState(faceUp));
        flip.Append(transform.DOScaleX(baseScale.x, flipDuration * 0.5f).SetEase(Ease.OutBack));
    }

    void ApplyFaceState(bool faceUp)
    {
        if (faceDownOverlay != null) faceDownOverlay.SetActive(!faceUp);
    }

    public void SetMatched()
    {
        IsMatched = true;
        isInteractable = false;

        if (iconRenderer != null)
        {
            iconRenderer.DOKill();
            iconRenderer.DOColor(matchedTint, 0.2f);
        }

        transform.DOKill();
        transform.localScale = baseScale;
        transform.DOPunchScale(baseScale * matchPunchScale, 0.35f, 6, 0.7f);
    }

    public void ShakeMismatch()
    {
        transform.DOKill();
        transform.localScale = baseScale;
        transform.DOShakePosition(mismatchShakeDuration, mismatchShakeStrength, 12, 90, false, true);
    }

    public void SetInteractable(bool value)
    {
        isInteractable = value;
    }

    void Update()
    {
        if (!isInteractable || IsMatched || IsFaceUp || Pointer.current == null) return;
        if (!Pointer.current.press.wasPressedThisFrame) return;

        Vector2 touchWorld = GetPointerWorldPosition();
        if (IsBestCandidateForTouch(touchWorld))
        {
            OnCardTapped?.Invoke(this);
        }
    }

    Vector2 GetPointerWorldPosition()
    {
        Camera cam = ActiveCam;
        if (cam == null) return Vector2.zero;

        Vector2 ptrPos = Pointer.current.position.ReadValue();
        float distToPlane = -cam.transform.position.z;
        Vector3 world = cam.ScreenToWorldPoint(new Vector3(ptrPos.x, ptrPos.y, distToPlane));
        return new Vector2(world.x, world.y);
    }

    bool IsBestCandidateForTouch(Vector2 touchPos)
    {
        float myDist = Vector2.Distance((Vector2)transform.position, touchPos);
        if (myDist > hitRadius) return false;

        MemoryCardTapHandler[] allCards = transform.parent != null ? transform.parent.GetComponentsInChildren<MemoryCardTapHandler>() : FindObjectsByType<MemoryCardTapHandler>(FindObjectsSortMode.None);

        for (int i = 0; i < allCards.Length; i++)
        {
            MemoryCardTapHandler other = allCards[i];
            if (other == this || !other.isInteractable || other.IsMatched || other.IsFaceUp) continue;

            float otherDist = Vector2.Distance((Vector2)other.transform.position, touchPos);
            if (otherDist < other.hitRadius && otherDist < myDist)
                return false;
        }

        return true;
    }

    void OnDestroy()
    {
        transform.DOKill();
        if (iconRenderer != null) iconRenderer.DOKill();
        OnCardTapped = null;
    }
}
