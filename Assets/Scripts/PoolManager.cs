using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Sistema de Object Pooling Centralizado y Agnóstico.
/// Blindado contra destrucción de instancias en descargas de escenas aditivas.
/// </summary>
public class PoolManager : MonoBehaviour
{
    public static PoolManager Instance { get; private set; }

    [Header("Configuración Global")]
    [SerializeField] private int defaultCapacity = 10;
    [SerializeField] private int maxSize = 100;

    private readonly Dictionary<int, ObjectPool<GameObject>> _pools = new Dictionary<int, ObjectPool<GameObject>>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    /// <summary>
    /// Spawnea un objeto reciclado desde el pool correspondiente o crea uno nuevo si fue destruido.
    /// </summary>
    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
    {
        if (prefab == null) return null;

        int poolKey = prefab.GetInstanceID();

        if (!_pools.TryGetValue(poolKey, out ObjectPool<GameObject> pool))
        {
            pool = new ObjectPool<GameObject>(
                createFunc: () =>
                {
                    GameObject instance = Instantiate(prefab);

                    if (!instance.TryGetComponent<PooledItemTracker>(out var tracker))
                        tracker = instance.AddComponent<PooledItemTracker>();

                    tracker.PoolKey = poolKey;
                    instance.SetActive(false);
                    return instance;
                },
                actionOnGet: obj =>
                {
                    if (obj != null) obj.SetActive(true);
                },
                actionOnRelease: obj =>
                {
                    if (obj != null) obj.SetActive(false);
                },
                actionOnDestroy: obj =>
                {
                    if (obj != null) Destroy(obj);
                },
                collectionCheck: false,
                defaultCapacity: defaultCapacity,
                maxSize: maxSize
            );

            _pools[poolKey] = pool;
        }

        // Bucle defensivo contra referencias muertas por UnloadScene
        GameObject spawnedObj = null;
        while (spawnedObj == null)
        {
            spawnedObj = pool.Get();
            if (spawnedObj == null)
            {
                spawnedObj = Instantiate(prefab);
                if (!spawnedObj.TryGetComponent<PooledItemTracker>(out var tracker))
                    tracker = spawnedObj.AddComponent<PooledItemTracker>();
                tracker.PoolKey = poolKey;
            }
        }

        if (parent != null) spawnedObj.transform.SetParent(parent);
        spawnedObj.transform.SetPositionAndRotation(position, rotation);

        return spawnedObj;
    }

    /// <summary>
    /// Devuelve el objeto a su piscina original.
    /// </summary>
    public void Despawn(GameObject instance)
    {
        if (instance == null) return;

        if (instance.TryGetComponent<PooledItemTracker>(out var tracker) && _pools.TryGetValue(tracker.PoolKey, out var pool))
        {
            pool.Release(instance);
        }
        else
        {
            Destroy(instance);
        }
    }
}

/// <summary>
/// Componente de rastreo interno que almacena la llave del pool al que pertenece la instancia.
/// </summary>
public class PooledItemTracker : MonoBehaviour
{
    [HideInInspector] public int PoolKey;
}