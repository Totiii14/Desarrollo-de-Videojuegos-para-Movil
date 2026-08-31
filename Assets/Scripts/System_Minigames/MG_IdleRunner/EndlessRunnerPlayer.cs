using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EndlessRunnerPlayer : MonoBehaviour, ICollectibleCollector
{
    public event Action OnObstacleHit;
    public event Action<int> OnCoinCollected;

    [Header("Salto")]
    [Tooltip("Velocidad vertical instantánea aplicada al saltar. La gravedad real se configura en Rigidbody2D.gravityScale.")]
    [SerializeField] private float jumpForce = 11f;

    [Tooltip("Multiplicador de gravedad aplicado mientras el player sube (velocidad vertical positiva). " +
        "1 = sin cambio; valores mayores acortan la subida para que el salto se sienta rápido y contundente " +
        "en vez de 'flotar' o deslizarse hacia arriba.")]
    [SerializeField] private float riseGravityMultiplier = 1.6f;

    [Tooltip("Multiplicador de gravedad aplicado solo mientras el player está cayendo (velocidad vertical negativa). " +
        "1 = sin cambio; valores mayores hacen la caída más rápida y pesada sin afectar la subida del salto.")]
    [SerializeField] private float fallGravityMultiplier = 2f;

    [Tooltip("Velocidad vertical instantánea (hacia abajo) aplicada al deslizar/soltar en el aire. " +
        "Permite reaccionar rápido contra obstáculos: en vez de esperar la caída normal, el player se tira de una.")]
    [SerializeField] private float fastFallForce = 20f;

    [Header("Detección de Suelo")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Visual")]
    [Tooltip("Punto donde se instancia la marioneta visual. Si se deja vacío, se usa este mismo transform.")]
    [SerializeField] private Transform visualPivot;

    [Header("Física")]
    [SerializeField] private Rigidbody2D playerRigidbody;

    IJumpInputSource inputSource = new PointerAndKeyboardJumpInput();
    GameObject currentPuppet;
    Vector3 startPosition;
    bool jumpRequested;
    bool fastFallRequested;
    bool isRunning;

    void Awake()
    {
        if (playerRigidbody == null) playerRigidbody = GetComponent<Rigidbody2D>();
        startPosition = transform.position;

        // El mundo se mueve, el jugador solo sube/baja: congelamos X y rotación física.
        playerRigidbody.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
    }

    public void SetInputSource(IJumpInputSource source)
    {
        inputSource = source ?? new PointerAndKeyboardJumpInput();
    }

    public void SetupPuppet(GameObject puppetPrefab)
    {
        if (currentPuppet != null)
        {
            Destroy(currentPuppet);
            currentPuppet = null;
        }

        if (puppetPrefab == null) return;

        Transform targetPivot = visualPivot != null ? visualPivot : transform;
        currentPuppet = Instantiate(puppetPrefab, targetPivot);
        currentPuppet.transform.localPosition = Vector3.zero;
        currentPuppet.transform.localRotation = Quaternion.identity;
        currentPuppet.transform.localScale = Vector3.one;
    }

    public void ResetForNewRun()
    {
        transform.position = startPosition;
        playerRigidbody.linearVelocity = Vector2.zero;
        playerRigidbody.angularVelocity = 0f;
        playerRigidbody.simulated = true;
        jumpRequested = false;
        fastFallRequested = false;
    }

    public void SetRunning(bool running)
    {
        isRunning = running;

        if (!running)
        {
            playerRigidbody.linearVelocity = Vector2.zero;
            playerRigidbody.simulated = false;
        }
        else
        {
            playerRigidbody.simulated = true;
        }
    }

    void Update()
    {
        if (!isRunning) return;

        if (inputSource.WasJumpPressedThisFrame())
            jumpRequested = true;

        if (inputSource.WasFastFallRequestedThisFrame())
            fastFallRequested = true;
    }

    void FixedUpdate()
    {
        if (!isRunning) return;

        ApplyExtraGravity();

        if (!jumpRequested && !fastFallRequested) return;

        bool isGrounded = groundCheck != null &&
            Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        // Salto simple: solo despega si está apoyado. En el aire el input se descarta
        // (no se guarda para el próximo aterrizaje) — así no hay doble salto posible.
        if (jumpRequested)
        {
            if (isGrounded)
            {
                Vector2 velocity = playerRigidbody.linearVelocity;
                velocity.y = jumpForce;
                playerRigidbody.linearVelocity = velocity;
            }

            jumpRequested = false;
        }

        // Fast fall: solo tiene sentido en el aire (contra el suelo no hay nada que "tirar").
        // Se descarta igual si está apoyado, para no arrastrar un pedido viejo al próximo salto.
        if (fastFallRequested)
        {
            if (!isGrounded)
            {
                Vector2 velocity = playerRigidbody.linearVelocity;
                velocity.y = -fastFallForce;
                playerRigidbody.linearVelocity = velocity;
            }

            fastFallRequested = false;
        }
    }

    void ApplyExtraGravity()
    {
        Vector2 velocity = playerRigidbody.linearVelocity;
        float multiplier = velocity.y > 0f ? riseGravityMultiplier : fallGravityMultiplier;
        if (multiplier <= 1f) return;

        velocity.y += Physics2D.gravity.y * playerRigidbody.gravityScale * (multiplier - 1f) * Time.fixedDeltaTime;
        playerRigidbody.linearVelocity = velocity;
    }

    public void CollectCoin(int amount)
    {
        if (!isRunning) return;
        OnCoinCollected?.Invoke(amount);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!isRunning) return;
        if (!other.CompareTag("Obstacle")) return;

        OnObstacleHit?.Invoke();
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
