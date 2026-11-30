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

    // Busca el animador si falta, acomoda los sockets de cosméticos y arranca el idle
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

        SpriteRenderer bodyRenderer = spriteTransform != null ? spriteTransform.GetComponent<SpriteRenderer>() : null;
        AlignSocketRenderOrder(headSocket, bodyRenderer);
        AlignSocketRenderOrder(eyesSocket, bodyRenderer);
        AlignSocketRenderOrder(bodySocket, bodyRenderer);
        AlignSocketRenderOrder(backSocket, bodyRenderer, -1);

        PlayBaseLoop(restart: false);
    }

    // Vuelve el sprite a su posición original al regresar al pool
    private void OnDisable()
    {
        ResetTransformState();
    }

    // Creature le pasa el set de animaciones de la especie
    public void InjectAnimationSet(CreatureAnimationSet newAnimationSet)
    {
        animationSet = newAnimationSet;
        PlayBaseLoop(restart: true);
    }

    // Cambia entre el idle normal y el herido. Si en ese momento está comiendo o recibiendo
    // una caricia, no la corta: el cambio se ve cuando termina esa animación.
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

    // Pasa a dormir o despierta
    public void SetSleeping(bool sleeping)
    {
        isSleeping = sleeping;
        PlayBaseLoop(restart: false);
    }

    // Animación de comer
    public void PlayEat()
    {
        TryPlayOnce(animationSet != null ? animationSet.eat : null);
    }

    // Animación de contenta (caricias, jugar, subir de nivel)
    public void PlayHappy()
    {
        TryPlayOnce(animationSet != null ? animationSet.pet : null);
    }

    // Rechazo de comida: usa su animación si existe, si no hace un sacudón
    public void PlaySad()
    {
        if (isSleeping) return;
        if (TryPlayOnce(animationSet != null ? animationSet.reject : null)) return;
        if (spriteTransform == null) return;

        ResetTransformState();
        spriteTransform.DOPunchRotation(new Vector3(0f, 0f, 15f), 0.4f, 5);
    }

    // Lee del inventario qué tiene equipado la especie activa y lo dibuja en cada socket
    public void RefreshCosmetics()
    {
        CosmeticInventoryManager inventory = CosmeticInventoryManager.Instance;
        if (inventory == null) return;

        SetCosmeticSprite(headSocket, inventory.GetEquipped(CosmeticSlot.Head));
        SetCosmeticSprite(eyesSocket, inventory.GetEquipped(CosmeticSlot.Eyes));
        SetCosmeticSprite(bodySocket, inventory.GetEquipped(CosmeticSlot.Body));
        SetCosmeticSprite(backSocket, inventory.GetEquipped(CosmeticSlot.Back));
    }

    // Pone como animación de fondo dormir o el idle, y la reproduce
    private void PlayBaseLoop(bool restart)
    {
        SpriteAnimationData clip = BaseLoop;
        if (sheetAnimator == null || clip == null) return;

        sheetAnimator.SetDefaultClip(clip);
        sheetAnimator.Play(clip, restartIfSame: restart);
    }

    // Reproduce una animación de una sola vez; al terminar el animador vuelve solo al loop de fondo.
    // Devuelve false si no se pudo (está dormida o falta el clip).
    private bool TryPlayOnce(SpriteAnimationData clip)
    {
        if (isSleeping || sheetAnimator == null || clip == null) return false;

        sheetAnimator.Play(clip, restartIfSame: true);
        return true;
    }

    // Deja un socket de cosmético justo delante (o detrás, con offset negativo) del cuerpo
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

    // Corta cualquier tween y devuelve el sprite a su posición y rotación originales
    private void ResetTransformState()
    {
        if (spriteTransform == null) return;

        spriteTransform.DOKill();
        spriteTransform.localPosition = originalPosition;
        spriteTransform.localRotation = originalRotation;
    }

    // Muestra el sprite de frente del cosmético, o esconde el socket si no hay nada equipado
    private static void SetCosmeticSprite(SpriteRenderer socket, CosmeticItem item)
    {
        if (socket == null) return;

        Sprite sprite = item != null ? item.FrontSprite : null;
        socket.sprite = sprite;
        socket.enabled = sprite != null;
    }
}
