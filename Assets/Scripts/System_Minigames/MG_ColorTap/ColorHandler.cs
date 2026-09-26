using System;
using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;

public class ColorHandler : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Detección de toque")]
    [SerializeField] private float hitRadius = 0.6f;

    [Header("Feedback")]
    [SerializeField] private float colorTweenDuration = 0.2f;
    [SerializeField] private float tapPunchScale = 0.2f;

    public event Action<ColorHandler> OnPouTapped;

    private Vector3 baseScale;
    private Color colorA;
    private Color colorB;
    private bool isInteractable = true;

    public int ColorGroup { get; private set; }

    public void Setup(int initialGroup, Color groupAColor, Color groupBColor)
    {
        colorA = groupAColor;
        colorB = groupBColor;
        ColorGroup = initialGroup;
        isInteractable = true;
        baseScale = transform.localScale;

        transform.DOKill();
        transform.localScale = baseScale;

        if (spriteRenderer != null)
        {
            spriteRenderer.DOKill();
            spriteRenderer.color = ColorGroup == 0 ? colorA : colorB;
        }
    }

    public void SetInteractable(bool value)
    {
        isInteractable = value;
    }

    public void ToggleGroup()
    {
        ColorGroup = ColorGroup == 0 ? 1 : 0;
        Color target = ColorGroup == 0 ? colorA : colorB;

        if (spriteRenderer != null)
        {
            spriteRenderer.DOKill();
            spriteRenderer.DOColor(target, colorTweenDuration);
        }

        transform.DOKill();
        transform.localScale = baseScale;
        transform.DOPunchScale(baseScale * tapPunchScale, 0.25f, 6, 0.6f);
    }

    void Update()
    {
        if (!isInteractable || Pointer.current == null) return;
        if (!Pointer.current.press.wasPressedThisFrame) return;

        Vector2 touchWorld = GetPointerWorldPosition();
        if (IsBestCandidateForTouch(touchWorld))
            OnPouTapped?.Invoke(this);
    }

    Camera cachedCam;
    Camera ActiveCam
    {
        get
        {
            if (cachedCam == null || !cachedCam.gameObject.activeInHierarchy)
                cachedCam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
            return cachedCam;
        }
    }

    Vector2 GetPointerWorldPosition()
    {
        Camera cam = ActiveCam;
        if (cam == null) 
            return Vector2.zero;

        Vector2 ptrPos = Pointer.current.position.ReadValue();
        float distToPlane = -cam.transform.position.z;
        Vector3 world = cam.ScreenToWorldPoint(new Vector3(ptrPos.x, ptrPos.y, distToPlane));
        return new Vector2(world.x, world.y);
    }

    bool IsBestCandidateForTouch(Vector2 touchPos)
    {
        float myDist = Vector2.Distance((Vector2)transform.position, touchPos);
        if (myDist > hitRadius) return false;

        ColorHandler[] allPous = transform.parent != null ? transform.parent.GetComponentsInChildren<ColorHandler>() : FindObjectsByType<ColorHandler>(FindObjectsSortMode.None);

        for (int i = 0; i < allPous.Length; i++)
        {
            ColorHandler other = allPous[i];
            if (other == this || !other.isInteractable) 
                continue;

            float otherDist = Vector2.Distance((Vector2)other.transform.position, touchPos);
            if (otherDist < other.hitRadius && otherDist < myDist)
                return false;
        }

        return true;
    }

    void OnDestroy()
    {
        transform.DOKill();
        if (spriteRenderer != null) spriteRenderer.DOKill();
        OnPouTapped = null;
    }
}
