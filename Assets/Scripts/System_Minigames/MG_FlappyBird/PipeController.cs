using UnityEngine;
using UnityEngine.Pool;

[RequireComponent(typeof(Rigidbody2D))]
public class PipeController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private Rigidbody2D pipeRigidbody;

    IObjectPool<PipeController> ownerPool;
    FlappyBirdController scoringTarget;
    bool hasScored;

    public void Configure(IObjectPool<PipeController> pool, FlappyBirdController target)
    {
        ownerPool = pool;
        scoringTarget = target;
        hasScored = false;

        // Se asegura de reactivar la física si venía de un estado "Congelado" anterior
        pipeRigidbody.simulated = true;
        pipeRigidbody.linearVelocity = Vector2.left * moveSpeed;
    }

    void Awake()
    {
        if (pipeRigidbody == null) pipeRigidbody = GetComponent<Rigidbody2D>();
    }

    void OnDisable()
    {
        if (pipeRigidbody != null) pipeRigidbody.linearVelocity = Vector2.zero;
    }

    /// <summary>Llamado por el Spawner al terminar el juego para evitar que el tubo siga avanzando.</summary>
    public void Freeze()
    {
        pipeRigidbody.linearVelocity = Vector2.zero;
        pipeRigidbody.simulated = false; // Apaga colisiones y físicas
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!hasScored && other.CompareTag("Player"))
        {
            hasScored = true;
            scoringTarget?.AddScore(1);
            return;
        }

        if (other.CompareTag("DespawnZone"))
        {
            ownerPool?.Release(this);
        }
    }
}