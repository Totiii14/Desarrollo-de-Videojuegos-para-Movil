using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteSheetAnimator : MonoBehaviour
{
    public event Action<SpriteAnimationData> OnAnimationCompleted;

    [Header("Normalización de Escala")]
    [Tooltip("Fuerza a que todos los sprites mantengan el mismo tamaño físico en unidades de mundo sin importar su resolución en píxeles.")]
    [SerializeField] private bool normalizeSpriteDimensions = true;
    [SerializeField] private Vector2 targetWorldSize = new Vector2(1.5f, 1.5f);

    private SpriteRenderer spriteRenderer;
    private SpriteAnimationData currentClip;
    private SpriteAnimationData defaultClip;

    private float timer;
    private int currentFrame = -1;
    private bool isPlaying;

    public SpriteAnimationData CurrentClip => isPlaying ? currentClip : null;

    private SpriteRenderer Renderer
    {
        get
        {
            if (spriteRenderer == null)
                spriteRenderer = GetComponent<SpriteRenderer>();
            return spriteRenderer;
        }
    }

    private void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void SetDefaultClip(SpriteAnimationData clip)
    {
        defaultClip = clip;
    }

    public void Play(SpriteAnimationData clip, bool restartIfSame = false)
    {
        if (clip == null || clip.FrameCount == 0) return;
        if (currentClip == clip && isPlaying && !restartIfSame) return;

        currentClip = clip;
        timer = 0f;
        currentFrame = 0;
        isPlaying = true;

        ApplyFrame(currentClip.Frames[0]);
    }

    public void Stop()
    {
        isPlaying = false;
        currentClip = null;
        currentFrame = -1;
    }

    /// <summary>
    /// Congela la animación exactamente en el fotograma que se está renderizando actualmente.
    /// </summary>
    public void FreezeCurrentFrame()
    {
        isPlaying = false;
    }

    /// <summary>
    /// Detiene la animación y restaura un sprite estático original.
    /// </summary>
    public void ResetToStaticSprite(Sprite staticSprite)
    {
        isPlaying = false;
        currentClip = null;
        currentFrame = -1;
        if (staticSprite != null)
        {
            ApplyFrame(staticSprite);
        }
    }

    private void Update()
    {
        if (!isPlaying || currentClip == null || currentClip.FrameCount == 0) return;

        timer += Time.deltaTime;
        int totalFrames = currentClip.FrameCount;
        int targetFrame = (int)(timer * currentClip.FramesPerSecond);

        if (currentClip.IsLooping)
        {
            targetFrame %= totalFrames;
            if (targetFrame != currentFrame)
            {
                currentFrame = targetFrame;
                ApplyFrame(currentClip.Frames[currentFrame]);
            }
        }
        else
        {
            if (targetFrame >= totalFrames)
            {
                isPlaying = false;
                var finishedClip = currentClip;
                currentClip = null;
                currentFrame = -1;

                OnAnimationCompleted?.Invoke(finishedClip);

                if (defaultClip != null)
                {
                    Play(defaultClip);
                }
            }
            else if (targetFrame != currentFrame)
            {
                currentFrame = targetFrame;
                ApplyFrame(currentClip.Frames[currentFrame]);
            }
        }
    }

    private void ApplyFrame(Sprite newSprite)
    {
        if (newSprite == null) return;

        Renderer.sprite = newSprite;

        if (normalizeSpriteDimensions)
        {
            Vector2 nativeSize = newSprite.bounds.size;
            if (nativeSize.x > 0f && nativeSize.y > 0f)
            {
                transform.localScale = new Vector3(
                    targetWorldSize.x / nativeSize.x,
                    targetWorldSize.y / nativeSize.y,
                    1f
                );
            }
        }
    }
}