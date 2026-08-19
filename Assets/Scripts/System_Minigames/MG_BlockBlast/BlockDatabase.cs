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

    /// <summary>
    /// Obtiene una figura aleatoria evitando repetir las que ya están en la mano actual.
    /// </summary>
    public BlockShapeData GetRandomShape(List<BlockShapeData> excludeList = null)
    {
        if (availableShapes == null || availableShapes.Length == 0) return null;

        float totalWeight = 0f;

        for (int i = 0; i < availableShapes.Length; i++)
        {
            if (availableShapes[i].shape == null) continue;

            // Si la figura ya está en la lista de exclusión, penalizamos su peso a 0 (o un valor mínimo)
            bool isExcluded = excludeList != null && excludeList.Contains(availableShapes[i].shape);
            if (!isExcluded)
            {
                totalWeight += availableShapes[i].weight;
            }
        }

        // Si todas las opciones posibles quedaron excluidas (ej. base de datos muy chica), fallback con peso total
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