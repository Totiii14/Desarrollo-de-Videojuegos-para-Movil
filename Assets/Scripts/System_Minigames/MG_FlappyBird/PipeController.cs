using UnityEngine;
using UnityEngine.Pool;

[RequireComponent(typeof(Rigidbody2D))]
public class PipeController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private Rigidbody2D pipeRigidbody;
    [SerializeField] private GameObject coinObject;

    IObjectPool<PipeController> ownerPool;
    FlappyBirdController scoringTarget;
    bool hasScored;
    const float MaxWorldXToDespawn = -15f; // Límite de seguridad absoluto en el eje X

    public void Configure(IObjectPool<PipeController> pool, FlappyBirdController target)
    {
        ownerPool = pool;
        scoringTarget = target;
        hasScored = false;

        pipeRigidbody.simulated = true;
        pipeRigidbody.linearVelocity = Vector2.left * moveSpeed;
    }

    public void ToggleCoin(bool active)
    {
        if (coinObject != null) coinObject.SetActive(active);
    }

    void Awake()
    {
        if (pipeRigidbody == null) pipeRigidbody = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        // Fallback de seguridad: Si por alguna razón pasa la zona de despawn, se recicla solo
        if (transform.position.x < MaxWorldXToDespawn && ownerPool != null)
        {
            ownerPool.Release(this);
        }
    }

    void OnDisable()
    {
        if (pipeRigidbody != null) pipeRigidbody.linearVelocity = Vector2.zero;
    }

    public void Freeze()
    {
        pipeRigidbody.linearVelocity = Vector2.zero;
        pipeRigidbody.simulated = false;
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