using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Shape_", menuName = "Minigames/BlockBlast/ShapeData")]
public class BlockShapeData : ScriptableObject
{
    [Header("Visuales y Puntuación")]
    public Color shapeColor = Color.white;
    public Sprite cellSprite;
    public int baseScore = 10;

    [Header("Matriz Lógica (5x5)")]
    [Tooltip("Marca las casillas para formar la figura. El centro (2,2) es el pivote.")]
    [SerializeField] private bool[] shapeMatrix = new bool[25]; // Representación plana de 5x5

    // Caché estático de posiciones para validación matemática Zero-Alloc
    [NonSerialized] private Vector2Int[] cachedOffsets;

    public IReadOnlyList<Vector2Int> LocalOffsets
    {
        get
        {
            if (cachedOffsets == null) CalculateOffsets();
            return cachedOffsets;
        }
    }

    private void CalculateOffsets()
    {
        var tempOffsets = new List<Vector2Int>(25);
        for (int y = 0; y < 5; y++)
        {
            for (int x = 0; x < 5; x++)
            {
                if (shapeMatrix[y * 5 + x])
                {
                    // Offset relativo al centro de la matriz (2, 2)
                    tempOffsets.Add(new Vector2Int(x - 2, 4 - y - 2));
                }
            }
        }
        cachedOffsets = tempOffsets.ToArray(); // Cero allocs futuros
    }
}