using UnityEngine;

public class EndlessLevelSegment : MonoBehaviour
{
    [Tooltip("Ancho en unidades de mundo")]
    [SerializeField] private float segmentLength = 10f;

    Collectible2D[] collectibles;
    EndlessObstacle[] obstacles;

    public float SegmentLength => segmentLength;
    public float RightEdgeX => transform.position.x + segmentLength;

    void Awake()
    {
        collectibles = GetComponentsInChildren<Collectible2D>(true);
        obstacles = GetComponentsInChildren<EndlessObstacle>(true);
    }

    public void ResetContent(bool withObstacles = true)
    {
        for (int i = 0; i < collectibles.Length; i++)
        {
            if (collectibles[i] != null) collectibles[i].gameObject.SetActive(true);
        }

        for (int i = 0; i < obstacles.Length; i++)
        {
            if (obstacles[i] != null) obstacles[i].gameObject.SetActive(withObstacles);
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
