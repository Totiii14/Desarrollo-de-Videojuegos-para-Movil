using UnityEngine;
using DG.Tweening;

[RequireComponent(typeof(SpriteRenderer))]
public class BoardCellView : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private Sprite defaultSprite;
    private Color defaultColor;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        // Cacheamos el sprite azul y el color que le configuraste en el inspector
        defaultSprite = spriteRenderer.sprite;
        defaultColor = spriteRenderer.color;
    }

    public void SetEmpty()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        spriteRenderer.sprite = defaultSprite;
        spriteRenderer.color = defaultColor;
    }

    public void SetPreview(BlockShapeData shape)
    {
        if (shape.cellSprite != null) spriteRenderer.sprite = shape.cellSprite;
        Color previewColor = shape.shapeColor;
        previewColor.a = 0.5f; // Semitransparente para preview
        spriteRenderer.color = previewColor;
    }

    public void SetFilled(BlockShapeData shape)
    {
        if (shape.cellSprite != null) spriteRenderer.sprite = shape.cellSprite;
        Color solidColor = shape.shapeColor;
        solidColor.a = 1f;
        spriteRenderer.color = solidColor;

        // Animación Juice al colocar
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
}