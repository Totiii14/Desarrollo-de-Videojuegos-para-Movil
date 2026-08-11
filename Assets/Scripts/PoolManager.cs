using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
/// Sistema de Object Pooling Definitivo y Agnóstico.
/// Combina búsqueda ultrarrápida (InstanceID) con la API nativa de Unity (UnityEngine.Pool).
/// Sirve para VFX, UI, Entidades, Proyectiles, etc. Cero configuraciones en el Inspector.
/// </summary>
public class PoolManager : MonoBehaviour
{
    public static PoolManager Instance { get; private set; }

    [Header("Configuración Global")]
    [SerializeField] private int defaultCapacity = 10;
    [SerializeField] private int maxSize = 100;

    // Diccionario basado en 'int' (InstanceID) garantiza búsquedas zero-allocation y ultra rápidas.
    private readonly Dictionary<int, ObjectPool<GameObject>> _pools = new Dictionary<int, ObjectPool<GameObject>>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        // Opcional: DontDestroyOnLoad(gameObject) si quieres que viva entre escenas.
    }

    /// <summary>
    /// Spawnea un prefab. Si no existe su pool, lo crea on-the-fly.
    /// </summary>
    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null)
    {
        if (prefab == null) return null;

        int poolKey = prefab.GetInstanceID();

        if (!_pools.TryGetValue(poolKey, out ObjectPool<GameObject> pool))
        {
            // Creación de la piscina la primera vez que se solicita un prefab específico.
            pool = new ObjectPool<GameObject>(
                createFunc: () =>
                {
                    GameObject instance = Instantiate(prefab);

                    // Auto-inyección del rastreador. Evita que el diseñador olvide poner el script.
                    if (!instance.TryGetComponent<PooledItemTracker>(out var tracker))
                        tracker = instance.AddComponent<PooledItemTracker>();

                    tracker.PoolKey = poolKey;

                    instance.SetActive(false);
                    return instance;
                },
                actionOnGet: obj => obj.SetActive(true),
                actionOnRelease: obj => obj.SetActive(false),
                actionOnDestroy: Destroy,
                collectionCheck: false, // Apagado en producción para máxima eficiencia
                defaultCapacity: defaultCapacity,
                maxSize: maxSize
            );

            _pools[poolKey] = pool;
        }

        GameObject spawnedObj = pool.Get();

        // Asignación de transform optimizada
        if (parent != null) spawnedObj.transform.SetParent(parent);
        spawnedObj.transform.SetPositionAndRotation(position, rotation);

        return spawnedObj;
    }

    /// <summary>
    /// Devuelve el objeto a su pool correspondiente leyendo su rastreador interno.
    /// </summary>
    public void Despawn(GameObject instance)
    {
        if (instance.TryGetComponent<PooledItemTracker>(out var tracker) && _pools.TryGetValue(tracker.PoolKey, out var pool))
        {
            pool.Release(instance);
        }
        else
        {
            Debug.LogWarning($"[GlobalPoolManager] El objeto {instance.name} no pertenece a ningún pool o perdió su tracker. Destruyendo fallback.");
            Destroy(instance);
        }
    }
}

/// <summary>
/// Componente inyectado dinámicamente para rastrear a qué pool pertenece esta instancia.
/// Mantenlo en el mismo archivo para no saturar tu jerarquía de scripts.
/// </summary>
public class PooledItemTracker : MonoBehaviour
{
    [HideInInspector] public int PoolKey;
}