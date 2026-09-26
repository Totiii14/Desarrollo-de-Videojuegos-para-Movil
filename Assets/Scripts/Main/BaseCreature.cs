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

    [Header("Sockets de Cosméticos")]
    [SerializeField] private SpriteRenderer headSocket;
    [SerializeField] private SpriteRenderer eyesSocket;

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

        SpriteRenderer bodyRenderer = spriteTransform != null ? spriteTransform.GetComponent<SpriteRenderer>() : null;
        AlignSocketRenderOrder(headSocket, bodyRenderer);
        AlignSocketRenderOrder(eyesSocket, bodyRenderer);
    }

    void AlignSocketRenderOrder(SpriteRenderer socket, SpriteRenderer bodyRenderer)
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

    /// <summary>
    /// Limpia tweens activos y restaura la transformaci�n local al estado neutro original.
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
        // Shake / Punch de rotaci�n limpio que siempre terminar� en Quaternion.identity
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

    SpriteRenderer GetSocket(CosmeticSlot slot)
    {
        switch (slot)
        {
            case CosmeticSlot.Head: return headSocket;
            case CosmeticSlot.Eyes: return eyesSocket;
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