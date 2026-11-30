using UnityEngine;
using DG.Tweening;

// El títere visual de la mascota en la base. No sabe nada de stats: Creature le dice
// qué hacer y este elige qué animación mostrar y dibuja los cosméticos equipados.
[DisallowMultipleComponent]
public class BaseCreature : MonoBehaviour
{
    [Header("Referencias Visuales y Animación")]
    [SerializeField] private SpriteSheetAnimator sheetAnimator;
    [SerializeField] private Transform spriteTransform;
    [SerializeField] private CreatureAnimationSet animationSet;

    [Header("Sockets de Cosméticos")]
    [SerializeField] private SpriteRenderer headSocket;
    [SerializeField] private SpriteRenderer eyesSocket;
    [SerializeField] private SpriteRenderer bodySocket;
    [SerializeField] private SpriteRenderer backSocket;

    private static readonly int OverlayBlendPropID = Shader.PropertyToID("_OverlayBlend");

    private SpriteRenderer bodyRenderer;
    private MaterialPropertyBlock propBlock;
    private float currentDirtiness = -1f;

    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private bool isSleeping;
    private bool isHurt;

    // El idle que corresponde: el "herido" si los stats están bajos (y existe el clip), si no el normal
    private SpriteAnimationData CurrentIdle =>
        animationSet == null ? null
        : (isHurt && animationSet.idleHurt != null ? animationSet.idleHurt : animationSet.idle);

    // La animación de fondo en loop: dormir o el idle que corresponda
    private SpriteAnimationData BaseLoop =>
        isSleeping && animationSet != null && animationSet.sleep != null ? animationSet.sleep : CurrentIdle;

    private void Awake()
    {
        if (spriteTransform != null)
        {
            originalPosition = spriteTransform.localPosition;
            originalRotation = spriteTransform.localRotation;
        }

        if (sheetAnimator == null)
            sheetAnimator = spriteTransform != null
                ? spriteTransform.GetComponent<SpriteSheetAnimator>()
                : GetComponentInChildren<SpriteSheetAnimator>();

        bodyRenderer = spriteTransform != null
            ? spriteTransform.GetComponent<SpriteRenderer>()
            : GetComponentInChildren<SpriteRenderer>();

        propBlock = new MaterialPropertyBlock();

        AlignSocketRenderOrder(headSocket, bodyRenderer);
        AlignSocketRenderOrder(eyesSocket, bodyRenderer);
        AlignSocketRenderOrder(bodySocket, bodyRenderer);
        AlignSocketRenderOrder(backSocket, bodyRenderer, -1);

        PlayBaseLoop(restart: false);
    }

    private void OnDisable()
    {
        ResetTransformState();
        SetDirtiness(0f);
        currentDirtiness = -1f;
    }

    public void InjectAnimationSet(CreatureAnimationSet newAnimationSet)
    {
        animationSet = newAnimationSet;
        PlayBaseLoop(restart: true);
    }

    public void SetHurt(bool hurt)
    {
        if (isHurt == hurt) return;

        SpriteAnimationData previousIdle = CurrentIdle;
        isHurt = hurt;

        if (sheetAnimator == null || isSleeping) return;

        sheetAnimator.SetDefaultClip(CurrentIdle);
        if (sheetAnimator.CurrentClip == previousIdle)
            sheetAnimator.Play(CurrentIdle);
    }

    // Modula _OverlayBlend en GPU por instancia (0 = limpio, 1 = sucio) sin duplicar el material
    public void SetDirtiness(float normalizedDirt)
    {
        if (bodyRenderer == null) return;

        normalizedDirt = Mathf.Clamp01(normalizedDirt);
        if (Mathf.Approximately(currentDirtiness, normalizedDirt)) return;

        currentDirtiness = normalizedDirt;
        bodyRenderer.GetPropertyBlock(propBlock);
        propBlock.SetFloat(OverlayBlendPropID, currentDirtiness);
        bodyRenderer.SetPropertyBlock(propBlock);
    }

    public void SetSleeping(bool sleeping)
    {
        isSleeping = sleeping;
        PlayBaseLoop(restart: false);
    }

    public void PlayEat()
    {
        TryPlayOnce(animationSet != null ? animationSet.eat : null);
    }

    public void PlayHappy()
    {
        TryPlayOnce(animationSet != null ? animationSet.pet : null);
    }

    public void PlaySad()
    {
        if (isSleeping) return;
        if (TryPlayOnce(animationSet != null ? animationSet.reject : null)) return;
        if (spriteTransform == null) return;

        ResetTransformState();
        spriteTransform.DOPunchRotation(new Vector3(0f, 0f, 15f), 0.4f, 5);
    }

    public void RefreshCosmetics()
    {
        CosmeticInventoryManager inventory = CosmeticInventoryManager.Instance;
        if (inventory == null) return;

        SetCosmeticSprite(headSocket, inventory.GetEquipped(CosmeticSlot.Head));
        SetCosmeticSprite(eyesSocket, inventory.GetEquipped(CosmeticSlot.Eyes));
        SetCosmeticSprite(bodySocket, inventory.GetEquipped(CosmeticSlot.Body));
        SetCosmeticSprite(backSocket, inventory.GetEquipped(CosmeticSlot.Back));
    }

    private void PlayBaseLoop(bool restart)
    {
        SpriteAnimationData clip = BaseLoop;
        if (sheetAnimator == null || clip == null) return;

        sheetAnimator.SetDefaultClip(clip);
        sheetAnimator.Play(clip, restartIfSame: restart);
    }

    private bool TryPlayOnce(SpriteAnimationData clip)
    {
        if (isSleeping || sheetAnimator == null || clip == null) return false;

        sheetAnimator.Play(clip, restartIfSame: true);
        return true;
    }

    private void AlignSocketRenderOrder(SpriteRenderer socket, SpriteRenderer targetBodyRenderer, int orderOffset = 1)
    {
        if (socket == null) return;

        if (spriteTransform != null)
        {
            Vector3 pos = socket.transform.localPosition;
            pos.z = spriteTransform.localPosition.z - (0.01f * orderOffset);
            socket.transform.localPosition = pos;
        }

        if (targetBodyRenderer != null)
        {
            socket.sortingLayerID = targetBodyRenderer.sortingLayerID;
            socket.sortingOrder = targetBodyRenderer.sortingOrder + orderOffset;
        }
    }

    private void ResetTransformState()
    {
        if (spriteTransform == null) return;

        spriteTransform.DOKill();
        spriteTransform.localPosition = originalPosition;
        spriteTransform.localRotation = originalRotation;
    }

    private static void SetCosmeticSprite(SpriteRenderer socket, CosmeticItem item)
    {
        if (socket == null) return;

        Sprite sprite = item != null ? item.FrontSprite : null;
        socket.sprite = sprite;
        socket.enabled = sprite != null;
    }
}