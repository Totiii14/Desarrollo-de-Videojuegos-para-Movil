using UnityEngine;
using DG.Tweening;

public class BaseCreature : MonoBehaviour
{
    [Header("Referencias Visuales")]
    [SerializeField] private Animator anim;
    [SerializeField] private Transform spriteTransform; // Para hacer animaciones por código (DOTween)

    [Header("Efectos")]
    [SerializeField] private ParticleSystem happyParticles;
    [SerializeField] private ParticleSystem sleepParticles;


    private Vector3 originalScale;


    void Awake()
    {
        // Guardamos la escala real del prefab para nunca perderla
        if (spriteTransform != null)
            originalScale = spriteTransform.localScale;
    }


    public void PlayEat(bool isFavorite)
    {
        if (anim != null) anim.SetTrigger("Eat");

        // GameFeel: Salto elástico al comer
        spriteTransform.DOKill();
        spriteTransform.localScale = originalScale;
        spriteTransform.DOPunchScale(originalScale * (isFavorite ? 0.25f : 0.1f), 0.3f, 1);

        if (isFavorite && happyParticles != null) happyParticles.Play();
    }

    public void PlayHappy()
    {
        if (anim != null) anim.SetTrigger("Happy");
        if (happyParticles != null) happyParticles.Play();

        spriteTransform.DOKill();
        spriteTransform.localScale = originalScale;

        spriteTransform.DOLocalJump(Vector3.zero, 0.2f, 1, 0.3f);
    }

    public void PlaySad()
    {
        if (anim != null) anim.SetTrigger("Sad");

        spriteTransform.DOKill();
        spriteTransform.DOPunchRotation(new Vector3(0, 0, 15f), 0.4f, 5);
    }

    public void SetSleeping(bool isSleeping)
    {
        if (anim != null) anim.SetBool("IsSleeping", isSleeping);

        if (isSleeping && sleepParticles != null) sleepParticles.Play();
        else if (!isSleeping && sleepParticles != null) sleepParticles.Stop();
    }
}