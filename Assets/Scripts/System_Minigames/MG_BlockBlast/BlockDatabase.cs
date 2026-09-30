using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "BlockDatabase", menuName = "Minigames/BlockBlast/Database")]
public class BlockDatabase : ScriptableObject
{
    [System.Serializable]
    public struct ShapeWeight
    {
        public BlockShapeData shape;
        public float weight;
    }

    public ShapeWeight[] availableShapes;

    // Obtiene una figura aleatoria -- evita repetir las que ya tiene actualmente
    public BlockShapeData GetRandomShape(List<BlockShapeData> excludeList = null)
    {
        if (availableShapes == null || availableShapes.Length == 0) return null;

        float totalWeight = 0f;

        for (int i = 0; i < availableShapes.Length; i++)
        {
            if (availableShapes[i].shape == null) continue;

            bool isExcluded = excludeList != null && excludeList.Contains(availableShapes[i].shape);
            if (!isExcluded)
            {
                totalWeight += availableShapes[i].weight;
            }
        }

        if (totalWeight <= 0f)
        {
            for (int i = 0; i < availableShapes.Length; i++)
                totalWeight += availableShapes[i].weight;
            excludeList = null;
        }

        float random = Random.Range(0f, totalWeight);

        for (int i = 0; i < availableShapes.Length; i++)
        {
            if (availableShapes[i].shape == null) continue;

            bool isExcluded = excludeList != null && excludeList.Contains(availableShapes[i].shape);
            if (isExcluded) continue;

            random -= availableShapes[i].weight;
            if (random <= 0f) return availableShapes[i].shape;
        }

        return availableShapes[0].shape;
    }
}