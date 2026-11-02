using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EndlessRunnerPlayer : MonoBehaviour, ICollectibleCollector
{
    public event Action OnObstacleHit;
    public event Action<int> OnCoinCollected;

    [Header("Puppet")]
    [SerializeField] private Transform visualPivot;
    private GameObject currentPuppet;

    [Header("Salto")]
    [SerializeField] private float jumpForce = 11f;
    [SerializeField] private float riseGravityMultiplier = 1.6f;
    [SerializeField] private float fallGravityMultiplier = 2f;
    [SerializeField] private float fastFallForce = 20f;

    [Header("Detección de Suelo")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float groundCheckRadius = 0.15f;
    [SerializeField] private LayerMask groundLayer;

    [Header("Física")]
    [SerializeField] private Rigidbody2D playerRigidbody;

    [Header("Audio")]
    [SerializeField] private AudioClip footstepSound;

    IJumpInputSource inputSource = new PointerAndKeyboardJumpInput();
    Vector3 startPosition;
    bool jumpRequested;
    bool fastFallRequested;
    bool isRunning;

    void Awake()
    {
        if (playerRigidbody == null) playerRigidbody = GetComponent<Rigidbody2D>();
        startPosition = transform.position;

        playerRigidbody.constraints = RigidbodyConstraints2D.FreezePositionX | RigidbodyConstraints2D.FreezeRotation;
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

        if (currentPuppet.TryGetComponent<BaseCreature>(out var creatureView))
        {
            creatureView.RefreshCosmetics();
        }
    }

    public void SetInputSource(IJumpInputSource source)
    {
        inputSource = source ?? new PointerAndKeyboardJumpInput();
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

        if (inputSource.WasJumpPressedThisFrame()) jumpRequested = true;

        if (inputSource.WasFastFallRequestedThisFrame()) fastFallRequested = true;
    }

    void FixedUpdate()
    {
        if (!isRunning) return;

        ApplyExtraGravity();

        bool isGrounded = groundCheck != null && Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);

        if (isGrounded && !jumpRequested && playerRigidbody.linearVelocity.y <= 0f)
            AudioManager.Play(footstepSound, overlap: false);

        if (!jumpRequested && !fastFallRequested) return;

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