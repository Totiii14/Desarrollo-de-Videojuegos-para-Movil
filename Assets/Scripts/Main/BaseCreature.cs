using UnityEngine;
using DG.Tweening;

public class BaseCreature : MonoBehaviour
{
    [Header("Referencias Visuales")]
    [SerializeField] private Animator anim;
    [SerializeField] private Transform spriteTransform;

    [Header("Efectos")]
    [SerializeField] private ParticleSystem happyParticles;
    [SerializeField] private ParticleSystem sleepParticles;

    private Vector3 originalScale;
    private Vector3 originalPosition;
    private Quaternion originalRotation;

    void Awake()
    {
        if (spriteTransform != null)
        {
            originalScale = spriteTransform.localScale;
            originalPosition = spriteTransform.localPosition;
            originalRotation = spriteTransform.localRotation;
        }
    }

    /// <summary>
    /// Limpia tweens activos y restaura la transformación local al estado neutro original.
    /// </summary>
    private void ResetTransformState()
    {
        if (spriteTransform == null) return;

        spriteTransform.DOKill();
        spriteTransform.localScale = originalScale;
        spriteTransform.localPosition = originalPosition;
        spriteTransform.localRotation = originalRotation;
    }

    public void PlayEat(bool isFavorite)
    {
        if (anim != null) anim.SetTrigger("Eat");

        ResetTransformState();
        spriteTransform.DOPunchScale(originalScale * (isFavorite ? 0.25f : 0.1f), 0.3f, 1);

        if (isFavorite && happyParticles != null) happyParticles.Play();
    }

    public void PlayHappy()
    {
        if (anim != null) anim.SetTrigger("Happy");
        if (happyParticles != null) happyParticles.Play();

        ResetTransformState();
        spriteTransform.DOLocalJump(originalPosition, 0.2f, 1, 0.3f);
    }

    public void PlaySad()
    {
        if (anim != null) anim.SetTrigger("Sad");

        ResetTransformState();
        // Shake / Punch de rotación limpio que siempre terminará en Quaternion.identity
        spriteTransform.DOPunchRotation(new Vector3(0f, 0f, 15f), 0.4f, 5);
    }

    public void SetSleeping(bool isSleeping)
    {
        if (anim != null) anim.SetBool("IsSleeping", isSleeping);

        if (isSleeping && sleepParticles != null) sleepParticles.Play();
        else if (!isSleeping && sleepParticles != null) sleepParticles.Stop();
    }

    void OnDisable()
    {
        ResetTransformState();
    }
}