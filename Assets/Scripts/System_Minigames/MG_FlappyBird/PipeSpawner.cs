using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public class PipeSpawner : MonoBehaviour
{
    [Header("Prefab y Pool")]
    [SerializeField] private PipeController pipePrefab;
    [SerializeField] private int defaultPoolCapacity = 6;
    [SerializeField] private int maxPoolSize = 12;

    [Header("Spawn")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private float spawnInterval = 1.6f;
    [SerializeField] private float verticalRange = 2f;
    [SerializeField] private FlappyBirdController birdController;

    IObjectPool<PipeController> pool;
    Coroutine spawnRoutine;

    // Lista para rastrear tubos activos en pantalla
    readonly List<PipeController> activePipes = new List<PipeController>(12);

    void Awake()
    {
        pool = new ObjectPool<PipeController>(
            createFunc: CreatePipe,
            actionOnGet: OnGetPipe,
            actionOnRelease: OnReleasePipe,
            actionOnDestroy: OnDestroyPipe,
            collectionCheck: false,
            defaultCapacity: defaultPoolCapacity,
            maxSize: maxPoolSize);
    }

    PipeController CreatePipe()
    {
        // Garantiza que la instancia nazca dentro de la jerarquía de ESTA escena aditiva
        PipeController pipe = Instantiate(pipePrefab, transform);
        pipe.gameObject.SetActive(false);
        return pipe;
    }

    void OnGetPipe(PipeController pipe)
    {
        pipe.gameObject.SetActive(true);
        activePipes.Add(pipe);
    }

    void OnReleasePipe(PipeController pipe)
    {
        activePipes.Remove(pipe);
        pipe.gameObject.SetActive(false);
    }

    void OnDestroyPipe(PipeController pipe)
    {
        if (pipe != null) Destroy(pipe.gameObject);
    }

    public void BeginSpawning()
    {
        ClearAllActivePipes(); // Limpieza preventiva antes de arrancar
        if (spawnRoutine != null) StopCoroutine(spawnRoutine);
        spawnRoutine = StartCoroutine(SpawnRoutine());
    }

    public void StopSpawningAndFreeze()
    {
        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }

        // Congela los tubos en pantalla al frame de la muerte
        for (int i = 0; i < activePipes.Count; i++)
        {
            if (activePipes[i] != null) activePipes[i].Freeze();
        }
    }

    /// <summary>
    /// Recicla todos los tubos vivos devolviéndolos al ObjectPool
    /// </summary>
    public void ClearAllActivePipes()
    {
        for (int i = activePipes.Count - 1; i >= 0; i--)
        {
            if (activePipes[i] != null)
            {
                pool.Release(activePipes[i]);
            }
        }
        activePipes.Clear();
    }

    IEnumerator SpawnRoutine()
    {
        WaitForSeconds wait = new WaitForSeconds(spawnInterval);
        while (true)
        {
            SpawnPipe();
            yield return wait;
        }
    }

    void SpawnPipe()
    {
        PipeController pipe = pool.Get();

        float yOffset = Random.Range(-verticalRange, verticalRange);
        Vector3 position = spawnPoint != null ? spawnPoint.position : transform.position;
        position.y += yOffset;

        pipe.transform.SetPositionAndRotation(position, Quaternion.identity);
        pipe.Configure(pool, birdController);
    }
}