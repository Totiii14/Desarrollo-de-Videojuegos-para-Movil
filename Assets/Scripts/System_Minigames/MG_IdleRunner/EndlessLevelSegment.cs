using UnityEngine;

public class EndlessLevelSegment : MonoBehaviour
{
    [Tooltip("Ancho en unidades de mundo de este segmento. Lo usa el Generator para encadenar el siguiente.")]
    [SerializeField] private float segmentLength = 10f;

    Collectible2D[] collectibles;

    public float SegmentLength => segmentLength;
    public float RightEdgeX => transform.position.x + segmentLength;

    void Awake()
    {
        // Hijos fijos del prefab (armados a mano en el Editor) — se cachean una sola vez.
        collectibles = GetComponentsInChildren<Collectible2D>(true);
    }

    public void ResetContent()
    {
        for (int i = 0; i < collectibles.Length; i++)
        {
            if (collectibles[i] != null) collectibles[i].gameObject.SetActive(true);
        }
    }

    public void PlaceAt(Vector3 position)
    {
        transform.position = position;
    }

    public void Translate(float deltaX)
    {
        transform.position += new Vector3(deltaX, 0f, 0f);
    }
}
