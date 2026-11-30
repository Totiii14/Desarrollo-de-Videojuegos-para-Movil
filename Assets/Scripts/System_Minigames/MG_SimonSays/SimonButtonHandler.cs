using System;
using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;

public class SimonButtonHandler : MonoBehaviour
{
    [Header("Identidad")]
    [SerializeField] private int buttonIndex;

    [Header("Referencias")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Detección de toque")]
    [SerializeField] private float hitRadius = 0.8f;

    [Header("Glow")]
    [SerializeField] private Color glowColor = Color.white;
    [SerializeField] private float glowPeakIntensity = 40f;
    [SerializeField] private float glowUpDuration = 0.15f;
    [SerializeField] private float glowDownDuration = 0.25f;

    [Header("Feedback de error")]
    [SerializeField] private float wrongShakeStrength = 0.15f;
    [SerializeField] private float wrongShakeDuration = 0.3f;

    static readonly int GlowPropertyID = Shader.PropertyToID("_Glow");
    static readonly int GlowColorPropertyID = Shader.PropertyToID("_GlowColor");

    public event Action<SimonButtonHandler> OnButtonTapped;

    Material material;
    Camera cachedCam;
    Tween glowTween;
    float currentGlow;
    bool isInteractable;

    public int ButtonIndex => buttonIndex;

    Camera ActiveCam
    {
        get
        {
            if (cachedCam == null || !cachedCam.gameObject.activeInHierarchy)
                cachedCam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
            return cachedCam;
        }
    }

    void Awake()
    {
        if (spriteRenderer != null)
        {
            material = spriteRenderer.material;
            material.SetColor(GlowColorPropertyID, glowColor);
            material.SetFloat(GlowPropertyID, 0f);
        }
    }

    public void SetInteractable(bool value)
    {
        isInteractable = value;
    }

    public void PlayLitFeedback()
    {
        glowTween?.Kill();
        SetGlow(0f);

        // Sin reciclar: si no, glowTween puede apuntar al tween de otro botón y matarlo a mitad del brillo
        glowTween = DOTween.Sequence()
            .Append(DOTween.To(() => currentGlow, SetGlow, glowPeakIntensity, glowUpDuration).SetEase(Ease.OutQuad))
            .Append(DOTween.To(() => currentGlow, SetGlow, 0f, glowDownDuration).SetEase(Ease.InQuad))
            .SetRecyclable(false)
            .OnKill(() => glowTween = null);
    }

    public void PlayWrongFeedback()
    {
        transform.DOKill();
        transform.DOShakePosition(wrongShakeDuration, wrongShakeStrength, 12, 90, false, true);
    }

    void SetGlow(float value)
    {
        currentGlow = value;
        if (material != null) 
            material.SetFloat(GlowPropertyID, value);
    }

    void Update()
    {
        if (!isInteractable || Pointer.current == null) return;
        if (!Pointer.current.press.wasPressedThisFrame) return;

        Vector2 touchWorld = GetPointerWorldPosition();
        if (IsBestCandidateForTouch(touchWorld))
            OnButtonTapped?.Invoke(this);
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

        SimonButtonHandler[] allButtons = transform.parent != null
            ? transform.parent.GetComponentsInChildren<SimonButtonHandler>()
            : FindObjectsByType<SimonButtonHandler>(FindObjectsSortMode.None);

        for (int i = 0; i < allButtons.Length; i++)
        {
            SimonButtonHandler other = allButtons[i];
            if (other == this || !other.isInteractable) continue;

            float otherDist = Vector2.Distance((Vector2)other.transform.position, touchPos);
            if (otherDist < other.hitRadius && otherDist < myDist)
                return false;
        }

        return true;
    }

    void OnDestroy()
    {
        glowTween?.Kill();
        transform.DOKill();
        OnButtonTapped = null;
    }
}
