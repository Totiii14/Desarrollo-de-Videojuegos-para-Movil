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
    [SerializeField] private SpriteRenderer backSocket;

    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private bool isSleeping;
    private bool isHurt;

    private SpriteAnimationData CurrentIdle =>
        animationSet == null ? null
        : (isHurt && animationSet.idleHurt != null ? animationSet.idleHurt : animationSet.idle);

    private void Awake()
    {
        if (spriteTransform != null)
        {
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
        AlignSocketRenderOrder(bodySocket, bodyRenderer);
        AlignSocketRenderOrder(backSocket, bodyRenderer, -1);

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

    private void AlignSocketRenderOrder(SpriteRenderer socket, SpriteRenderer bodyRenderer, int orderOffset = 1)
    {
        if (socket == null) return;

        if (spriteTransform != null)
        {
            Vector3 pos = socket.transform.localPosition;
            pos.z = spriteTransform.localPosition.z - (0.01f * orderOffset);
            socket.transform.localPosition = pos;
        }

        if (bodyRenderer != null)
        {
            socket.sortingLayerID = bodyRenderer.sortingLayerID;
            socket.sortingOrder = bodyRenderer.sortingOrder + orderOffset;
        }
    }

    private void ResetTransformState()
    {
        if (spriteTransform == null) return;

        spriteTransform.DOKill();
        spriteTransform.localPosition = originalPosition;
        spriteTransform.localRotation = originalRotation;
    }

    public void PlayEat(bool isFavorite)
    {
        if (isSleeping) return;

        if (sheetAnimator != null && animationSet != null && animationSet.eat != null)
            sheetAnimator.Play(animationSet.eat, restartIfSame: true);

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
    }

    public void PlaySad()
    {
        if (isSleeping) return;

        if (sheetAnimator != null && animationSet != null && animationSet.reject != null)
        {
            sheetAnimator.Play(animationSet.reject, restartIfSame: true);
        }
        else if (spriteTransform != null)
        {
            ResetTransformState();
            spriteTransform.DOPunchRotation(new Vector3(0f, 0f, 15f), 0.4f, 5);
        }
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
            case CosmeticSlot.Back: return backSocket;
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