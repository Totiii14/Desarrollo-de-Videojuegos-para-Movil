using UnityEngine;
using DG.Tweening;

[DisallowMultipleComponent]
public class BaseCreature : MonoBehaviour
{
    [Header("Referencias Visuales y Animación")]
    [SerializeField] private SpriteSheetAnimator sheetAnimator;
    [SerializeField] private Transform spriteTransform;
    [SerializeField] private CreatureAnimationSet animationSet;

    [Header("Efectos")]
    [SerializeField] private ParticleSystem happyParticles;
    [SerializeField] private ParticleSystem sleepParticles;

    [Header("Sockets de Cosméticos")]
    [SerializeField] private SpriteRenderer headSocket;
    [SerializeField] private SpriteRenderer eyesSocket;
    [SerializeField] private SpriteRenderer bodySocket;

    private Vector3 originalScale;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private bool isSleeping;
    private bool isHurt;

    // Idle a usar según el estado: el "hurt" si los stats están bajos y existe el clip
    private SpriteAnimationData CurrentIdle =>
        animationSet == null ? null
        : (isHurt && animationSet.idleHurt != null ? animationSet.idleHurt : animationSet.idle);

    private void Awake()
    {
        if (spriteTransform != null)
        {
            originalScale = spriteTransform.localScale;
            originalPosition = spriteTransform.localPosition;
            originalRotation = spriteTransform.localRotation;

            if (sheetAnimator == null)
                sheetAnimator = spriteTransform.GetComponent<SpriteSheetAnimator>();
        }
        else if (sheetAnimator == null)
        {
            sheetAnimator = GetComponentInChildren<SpriteSheetAnimator>();
        }

        SpriteRenderer bodyRenderer = spriteTransform != null ? spriteTransform.GetComponent<SpriteRenderer>() : null;
        AlignSocketRenderOrder(headSocket, bodyRenderer);
        AlignSocketRenderOrder(eyesSocket, bodyRenderer);

        InitializeDefaultAnimation();
    }

    private void InitializeDefaultAnimation()
    {
        if (sheetAnimator != null && CurrentIdle != null)
        {
            sheetAnimator.SetDefaultClip(CurrentIdle);
            sheetAnimator.Play(CurrentIdle);
        }
    }

    public void InjectAnimationSet(CreatureAnimationSet newAnimationSet)
    {
        animationSet = newAnimationSet;
        if (sheetAnimator != null && animationSet != null)
        {
            sheetAnimator.SetDefaultClip(isSleeping ? animationSet.sleep : CurrentIdle);
            sheetAnimator.Play(isSleeping ? animationSet.sleep : CurrentIdle, restartIfSame: true);
        }
    }

    /// <summary>
    /// Cambia entre el idle normal y el idle "hurt". No interrumpe eat/pet/sleep:
    /// solo cambia el clip por defecto, y si ya estaba en idle lo reemplaza al instante.
    /// </summary>
    public void SetHurt(bool hurt)
    {
        if (isHurt == hurt) return;

        SpriteAnimationData previousIdle = CurrentIdle;
        isHurt = hurt;

        if (sheetAnimator == null || animationSet == null || isSleeping) return;

        sheetAnimator.SetDefaultClip(CurrentIdle);
        if (sheetAnimator.CurrentClip == previousIdle)
            sheetAnimator.Play(CurrentIdle);
    }

    private void AlignSocketRenderOrder(SpriteRenderer socket, SpriteRenderer bodyRenderer)
    {
        if (socket == null) return;

        if (spriteTransform != null)
        {
            Vector3 pos = socket.transform.localPosition;
            pos.z = spriteTransform.localPosition.z - 0.01f;
            socket.transform.localPosition = pos;
        }

        if (bodyRenderer != null)
        {
            socket.sortingLayerID = bodyRenderer.sortingLayerID;
            socket.sortingOrder = bodyRenderer.sortingOrder + 1;
        }
    }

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
        if (isSleeping) return;

        if (sheetAnimator != null && animationSet != null && animationSet.eat != null)
            sheetAnimator.Play(animationSet.eat, restartIfSame: true);

        //ResetTransformState();
        //spriteTransform.DOPunchScale(originalScale * (isFavorite ? 0.25f : 0.1f), 0.3f, 1);

        if (isFavorite && happyParticles != null)
            happyParticles.Play();
    }

    public void PlayHappy()
    {
        if (isSleeping) return;

        if (sheetAnimator != null && animationSet != null && animationSet.pet != null)
            sheetAnimator.Play(animationSet.pet, restartIfSame: true);

        if (happyParticles != null)
            happyParticles.Play();

        //ResetTransformState();
        //spriteTransform.DOLocalJump(originalPosition, 0.2f, 1, 0.3f);
    }

    public void PlaySad()
    {
        if (isSleeping) return;

        ResetTransformState();
        spriteTransform.DOPunchRotation(new Vector3(0f, 0f, 15f), 0.4f, 5);
    }

    public void SetSleeping(bool sleeping)
    {
        isSleeping = sleeping;

        if (sheetAnimator != null && animationSet != null)
        {
            if (isSleeping && animationSet.sleep != null)
            {
                sheetAnimator.SetDefaultClip(animationSet.sleep);
                sheetAnimator.Play(animationSet.sleep);
            }
            else if (!isSleeping && CurrentIdle != null)
            {
                sheetAnimator.SetDefaultClip(CurrentIdle);
                sheetAnimator.Play(CurrentIdle);
            }
        }

        if (sleepParticles != null)
        {
            if (isSleeping) sleepParticles.Play();
            else sleepParticles.Stop();
        }
    }

    private void OnDisable()
    {
        ResetTransformState();
    }

    private SpriteRenderer GetSocket(CosmeticSlot slot)
    {
        switch (slot)
        {
            case CosmeticSlot.Head: return headSocket;
            case CosmeticSlot.Eyes: return eyesSocket;
            case CosmeticSlot.Body: return bodySocket;
            default: return null;
        }
    }

    public void SetCosmeticSprite(CosmeticSlot slot, Sprite sprite)
    {
        SpriteRenderer socket = GetSocket(slot);
        if (socket == null) return;

        socket.sprite = sprite;
        socket.enabled = sprite != null;
    }

    public void RefreshCosmetics()
    {
        if (CosmeticInventoryManager.Instance == null) return;

        SetCosmeticSprite(CosmeticSlot.Head, CosmeticInventoryManager.Instance.GetEquipped(CosmeticSlot.Head)?.FrontSprite);
        SetCosmeticSprite(CosmeticSlot.Eyes, CosmeticInventoryManager.Instance.GetEquipped(CosmeticSlot.Eyes)?.FrontSprite);
        SetCosmeticSprite(CosmeticSlot.Body, CosmeticInventoryManager.Instance.GetEquipped(CosmeticSlot.Body)?.FrontSprite);
        SetCosmeticSprite(CosmeticSlot.Back, CosmeticInventoryManager.Instance.GetEquipped(CosmeticSlot.Back)?.FrontSprite);
    }
}