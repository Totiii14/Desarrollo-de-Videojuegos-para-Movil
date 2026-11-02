using UnityEngine;

[DisallowMultipleComponent]
public class SideViewCreaturePuppet : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private SpriteSheetAnimator sheetAnimator;
    [SerializeField] private CreatureAnimationSet animationSet;

    [Header("Sockets Cosméticos Laterales")]
    [SerializeField] private SpriteRenderer headSocket;
    [SerializeField] private SpriteRenderer eyesSocket;

    public enum LocomotionState { None, Idle, Run, Jump, Fly }
    private LocomotionState currentState = LocomotionState.None;
    private Sprite originalDefaultSprite;
    private SpriteRenderer mainRenderer;

    private void Awake()
    {
        if (sheetAnimator == null)
            sheetAnimator = GetComponentInChildren<SpriteSheetAnimator>();

        mainRenderer = GetComponentInChildren<SpriteRenderer>();
        if (mainRenderer != null)
            originalDefaultSprite = mainRenderer.sprite;
    }

    public void InjectAnimationSet(CreatureAnimationSet newAnimationSet)
    {
        animationSet = newAnimationSet;
        currentState = LocomotionState.None;
    }

    public void PlayLocomotion(LocomotionState state, bool forceRestart = false)
    {
        if (sheetAnimator == null || animationSet == null) return;
        if (currentState == state && !forceRestart) return;

        currentState = state;

        switch (state)
        {
            case LocomotionState.Idle:
                if (animationSet.idle != null)
                {
                    sheetAnimator.SetDefaultClip(animationSet.idle);
                    sheetAnimator.Play(animationSet.idle, restartIfSame: forceRestart);
                }
                break;

            case LocomotionState.Run:
                if (animationSet.run != null)
                {
                    sheetAnimator.SetDefaultClip(animationSet.run);
                    sheetAnimator.Play(animationSet.run, restartIfSame: forceRestart);
                }
                else if (animationSet.idle != null)
                {
                    sheetAnimator.Play(animationSet.idle);
                }
                break;

            case LocomotionState.Jump:
                if (animationSet.jump != null)
                {
                    sheetAnimator.Play(animationSet.jump, restartIfSame: true);
                }
                break;

            case LocomotionState.Fly:
                SpriteAnimationData flyingClip = animationSet.fly != null ? animationSet.fly : animationSet.jump;
                if (flyingClip != null)
                {
                    sheetAnimator.Play(flyingClip, restartIfSame: forceRestart);
                }
                break;
        }
    }

    /// <summary>
    /// Congela la animación al morir. 
    /// Si restoreInitialSprite es true, restaura el sprite neutro original del prefab. 
    /// Si es false, deja congelado el último fotograma visible de la animación.
    /// </summary>
    public void FreezeOnDeath(bool restoreInitialSprite = false)
    {
        currentState = LocomotionState.None;

        if (sheetAnimator == null) return;

        if (restoreInitialSprite && originalDefaultSprite != null)
        {
            sheetAnimator.ResetToStaticSprite(originalDefaultSprite);
        }
        else
        {
            sheetAnimator.FreezeCurrentFrame();
        }
    }

    public void RefreshCosmetics()
    {
        if (CosmeticInventoryManager.Instance == null) return;

        if (headSocket != null)
        {
            Sprite headSprite = CosmeticInventoryManager.Instance.GetEquipped(CosmeticSlot.Head)?.SideSprite;
            headSocket.sprite = headSprite;
            headSocket.enabled = headSprite != null;
        }

        if (eyesSocket != null)
        {
            Sprite eyesSprite = CosmeticInventoryManager.Instance.GetEquipped(CosmeticSlot.Eyes)?.SideSprite;
            eyesSocket.sprite = eyesSprite;
            eyesSocket.enabled = eyesSprite != null;
        }
    }
}