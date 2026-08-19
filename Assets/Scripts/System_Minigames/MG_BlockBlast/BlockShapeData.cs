using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Shape_", menuName = "Minigames/BlockBlast/ShapeData")]
public class BlockShapeData : ScriptableObject
{
    [Header("Visuales y Puntuación")]
    public Color shapeColor = Color.white;
    public Sprite cellSprite;
    public Material cellMaterial;
    public int baseScore = 10;

    [Header("Matriz Lógica (5x5)")]
    [SerializeField] private bool[] shapeMatrix = new bool[25];

    [NonSerialized] private Vector2Int[] cachedOffsets;
    [NonSerialized] private float cachedHitRadius;

    public IReadOnlyList<Vector2Int> LocalOffsets
    {
        get
        {
            if (cachedOffsets == null) CalculateOffsets();
            return cachedOffsets;
        }
    }

    public float HitRadius
    {
        get
        {
            if (cachedOffsets == null) CalculateOffsets();
            return cachedHitRadius;
        }
    }

    private void CalculateOffsets()
    {
        var tempOffsets = new List<Vector2Int>(25);
        float maxDistSqr = 0f;

        for (int y = 0; y < 5; y++)
        {
            for (int x = 0; x < 5; x++)
            {
                if (shapeMatrix[y * 5 + x])
                {
                    Vector2Int offset = new Vector2Int(x - 2, 4 - y - 2);
                    tempOffsets.Add(offset);

                    float distSqr = offset.x * offset.x + offset.y * offset.y;
                    if (distSqr > maxDistSqr) maxDistSqr = distSqr;
                }
            }
        }
        cachedOffsets = tempOffsets.ToArray();
        // Radio dinámico basado en la pieza más lejana al centro (+ un margen de 0.5 para el dedo)
        cachedHitRadius = Mathf.Sqrt(maxDistSqr) + 0.8f;
    }
}