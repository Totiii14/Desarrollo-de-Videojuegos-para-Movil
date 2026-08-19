using UnityEngine;
using DG.Tweening;

[RequireComponent(typeof(SpriteRenderer))]
public class BoardCellView : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private Sprite defaultSprite;
    private Color defaultColor;

    public bool IsFilled { get; private set; } // O(1) Check

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        defaultSprite = spriteRenderer.sprite;
        defaultColor = spriteRenderer.color;
    }

    public void SetEmpty()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.sprite = defaultSprite;
        spriteRenderer.color = defaultColor;
        IsFilled = false;
    }

    public void SetPreview(BlockShapeData shape)
    {
        if (shape.cellSprite != null)
        {
            spriteRenderer.sprite = shape.cellSprite;
            //spriteRenderer.material = shape.cellMaterial;
        }

        Color previewColor = shape.shapeColor;
        previewColor.a = 0.5f;
        spriteRenderer.color = previewColor;
        // No marcamos IsFilled = true porque es solo preview
    }

    public void SetFilled(BlockShapeData shape)
    {
        if (shape.cellSprite != null) 
        {
            spriteRenderer.sprite = shape.cellSprite;
            //spriteRenderer.material = shape.cellMaterial;
        }
        Color solidColor = shape.shapeColor;
        solidColor.a = 1f;
        spriteRenderer.color = solidColor;
        IsFilled = true;

        transform.DOKill();
        transform.localScale = Vector3.one;
        transform.DOPunchScale(Vector3.one * 0.15f, 0.15f, 1);
    }

    public void AnimateClear()
    {
        transform.DOKill();
        transform.DOScale(Vector3.zero, 0.2f).SetEase(Ease.InBack).OnComplete(() =>
        {
            SetEmpty();
            transform.localScale = Vector3.one;
        });
    }

    public void KillTweens() => transform.DOKill();
}