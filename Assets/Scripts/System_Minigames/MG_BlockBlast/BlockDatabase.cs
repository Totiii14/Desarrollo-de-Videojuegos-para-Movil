using UnityEngine;

[CreateAssetMenu(fileName = "BlockDatabase", menuName = "Minigames/BlockBlast/Database")]
public class BlockDatabase : ScriptableObject
{
    [System.Serializable]
    public struct ShapeWeight
    {
        public BlockShapeData shape;
        public float weight; // Probabilidad de spawn
    }

    public ShapeWeight[] availableShapes;

    public BlockShapeData GetRandomShape()
    {
        // Algoritmo de selección por peso (ruleta)
        float totalWeight = 0f;
        for (int i = 0; i < availableShapes.Length; i++) totalWeight += availableShapes[i].weight;

        float random = Random.Range(0f, totalWeight);
        for (int i = 0; i < availableShapes.Length; i++)
        {
            random -= availableShapes[i].weight;
            if (random <= 0f) return availableShapes[i].shape;
        }
        return availableShapes[0].shape; // Fallback de seguridad
    }
}