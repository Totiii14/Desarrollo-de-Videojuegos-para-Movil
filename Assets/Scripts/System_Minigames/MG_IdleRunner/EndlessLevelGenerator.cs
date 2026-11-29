using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class EndlessLevelGenerator : MonoBehaviour
{
    [Header("Segmentos")]
    [SerializeField] private EndlessLevelSegment[] segmentPrefabs;

    [Header("Referencias")]
    [SerializeField] private Transform playerReference;
    [SerializeField] private EndlessDifficulty difficulty;

    [Header("Configuración de Generación")]
    [SerializeField] private int activeSegments = 4;
    [SerializeField] private int poolSize = 8;
    [SerializeField] private float distanceAheadToGenerate = 20f;
    [SerializeField] private float distanceBehindToRecycle = 5f;
    [SerializeField] private float groundY = 0f;
    [SerializeField] private int safeStartSegments = 1;

    readonly Dictionary<EndlessLevelSegment, IObjectPool<EndlessLevelSegment>> poolsByPrefab = new Dictionary<EndlessLevelSegment, IObjectPool<EndlessLevelSegment>>();
    readonly Dictionary<EndlessLevelSegment, EndlessLevelSegment> prefabByInstance = new Dictionary<EndlessLevelSegment, EndlessLevelSegment>();
    readonly List<EndlessLevelSegment> activeList = new List<EndlessLevelSegment>(8);
    float frontierX;
    bool isActive;

    void Awake()
    {
        if (segmentPrefabs == null) return;

        for (int i = 0; i < segmentPrefabs.Length; i++)
        {
            EndlessLevelSegment prefab = segmentPrefabs[i];
            if (prefab == null || poolsByPrefab.ContainsKey(prefab)) continue;

            poolsByPrefab[prefab] = new ObjectPool<EndlessLevelSegment>(
                createFunc: () => CreateSegment(prefab),
                actionOnGet: OnGetSegment,
                actionOnRelease: OnReleaseSegment,
                actionOnDestroy: OnDestroySegment,
                collectionCheck: false,
                defaultCapacity: Mathf.Max(1, activeSegments),
                maxSize: Mathf.Max(activeSegments, poolSize));
        }
    }

    EndlessLevelSegment CreateSegment(EndlessLevelSegment prefab)
    {
        EndlessLevelSegment segment = Instantiate(prefab, transform);
        segment.gameObject.SetActive(false);
        prefabByInstance[segment] = prefab;
        return segment;
    }

    void OnGetSegment(EndlessLevelSegment segment)
    {
        if (segment == null || segment.gameObject == null) return;
        segment.gameObject.SetActive(true);
    }

    void OnReleaseSegment(EndlessLevelSegment segment)
    {
        if (segment == null || segment.gameObject == null) return;
        segment.gameObject.SetActive(false);
    }

    void OnDestroySegment(EndlessLevelSegment segment)
    {
        if (segment != null) Destroy(segment.gameObject);
    }

    public void PrepareLevel()
    {
        isActive = false;
        ClearAllActive();

        float startX = playerReference != null ? playerReference.position.x : 0f;
        frontierX = startX;

        int spawned = 0;
        while (frontierX - startX < distanceAheadToGenerate)
        {
            SpawnNextSegment(withObstacles: spawned >= safeStartSegments);
            spawned++;
        }
    }

    public void StartMoving()
    {
        isActive = true;
    }

    public void StopGenerating()
    {
        isActive = false;
    }

    void ClearAllActive()
    {
        for (int i = activeList.Count - 1; i >= 0; i--)
        {
            ReleaseSegment(activeList[i]);
        }
        activeList.Clear();
    }

    void Update()
    {
        if (!isActive || playerReference == null || difficulty == null) return;

        float deltaX = -difficulty.CurrentSpeed * Time.deltaTime;

        for (int i = 0; i < activeList.Count; i++)
        {
            activeList[i].Translate(deltaX);
        }
        frontierX += deltaX;

        float playerX = playerReference.position.x;

        while (frontierX - playerX < distanceAheadToGenerate)
        {
            SpawnNextSegment();
        }

        while (activeList.Count > 0 && activeList[0].RightEdgeX < playerX - distanceBehindToRecycle)
        {
            EndlessLevelSegment oldest = activeList[0];
            activeList.RemoveAt(0);
            ReleaseSegment(oldest);
        }
    }

    void SpawnNextSegment(bool withObstacles = true)
    {
        EndlessLevelSegment prefab = PickRandomPrefab();
        if (prefab == null || !poolsByPrefab.TryGetValue(prefab, out IObjectPool<EndlessLevelSegment> pool)) return;

        EndlessLevelSegment segment = pool.Get();
        if (segment == null) return;

        segment.PlaceAt(new Vector3(frontierX, groundY, 0f));
        segment.ResetContent(withObstacles);

        activeList.Add(segment);
        frontierX += segment.SegmentLength;
    }

    void ReleaseSegment(EndlessLevelSegment segment)
    {
        if (segment == null) return;
        if (prefabByInstance.TryGetValue(segment, out EndlessLevelSegment prefab) &&
            poolsByPrefab.TryGetValue(prefab, out IObjectPool<EndlessLevelSegment> pool))
        {
            pool.Release(segment);
        }
    }

    EndlessLevelSegment PickRandomPrefab()
    {
        if (segmentPrefabs == null || segmentPrefabs.Length == 0) return null;
        return segmentPrefabs[Random.Range(0, segmentPrefabs.Length)];
    }
}
