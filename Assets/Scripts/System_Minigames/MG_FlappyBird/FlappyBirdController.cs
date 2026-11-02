using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class FlappyBirdController : MonoBehaviour, IMinigameController, ICollectibleCollector
{
    public event Action<MinigameResult> OnMinigameCompleted;

    [Header("Referencias Visuales y Físicas")]
    [SerializeField] private Transform visualPivot;
    [SerializeField] private PuppetRotator2D puppetRotator;
    [SerializeField] private Rigidbody2D birdRigidbody;
    [SerializeField] private PipeSpawner pipeSpawner;
    [SerializeField] private MinigameHUDView hudView;
    [SerializeField] private MinigameEndgameModalView endgameModal;

    [Header("Configuración de Vuelo")]
    [SerializeField] private float flapImpulse = 6f;
    [SerializeField] private float maxFallSpeed = -12f;
    [SerializeField] private float reviveInvulnerabilityDuration = 2f;

    [Header("Cinemática de Distancia")]
    [Tooltip("Velocidad horizontal con la que se desplazan los tubos (debe coincidir con PipeController.moveSpeed)")]
    [SerializeField] private float worldScrollSpeed = 3f;

    private GameObject currentPuppet;
    private string minigameID = "flappy_bird";
    private int score;
    private int coinsCollected;
    private float distanceTraveled;
    private float startTime;
    private bool isRunning;
    private bool tapRequested;
    private bool isInvulnerable;

    private void Awake()
    {
        if (birdRigidbody == null)
            birdRigidbody = GetComponent<Rigidbody2D>();

        if (MinigameManager.Instance != null)
            MinigameManager.Instance.RegisterController(this);

        if (endgameModal == null)
            endgameModal = FindAnyObjectByType<MinigameEndgameModalView>(FindObjectsInactive.Include);

        if (endgameModal != null)
        {
            endgameModal.OnReviveConfirmed += ResumeFromRevive;
            endgameModal.OnModalFinalized += ConfirmGameOverAndExit;
        }
        else
        {
            Debug.LogError("[FlappyBirdController] MinigameEndgameModalView no encontrado en escena.");
        }

        if (hudView != null)
        {
            hudView.BindQuitAction(AbandonMinigame);
        }
    }

    private void OnDestroy()
    {
        if (endgameModal != null)
        {
            endgameModal.OnReviveConfirmed -= ResumeFromRevive;
            endgameModal.OnModalFinalized -= ConfirmGameOverAndExit;
        }
    }

    public void Initialize(MinigameInitData data)
    {
        minigameID = string.IsNullOrEmpty(data.MinigameID) ? "flappy_bird" : data.MinigameID;
        score = 0;
        coinsCollected = 0;
        distanceTraveled = 0f;
        isRunning = false;
        tapRequested = false;
        isInvulnerable = false;

        birdRigidbody.linearVelocity = Vector2.zero;
        birdRigidbody.angularVelocity = 0f;
        birdRigidbody.simulated = true;

        if (puppetRotator != null) puppetRotator.ResetRotation();
        if (hudView != null) hudView.ResetHUD();
        if (endgameModal != null) endgameModal.ResetState();

        if (data.VisualPuppetPrefab != null)
        {
            Transform targetPivot = visualPivot != null ? visualPivot : transform;
            if (currentPuppet != null) Destroy(currentPuppet);

            currentPuppet = Instantiate(data.VisualPuppetPrefab, targetPivot);
            currentPuppet.transform.localPosition = Vector3.zero;
            currentPuppet.transform.localRotation = Quaternion.identity;
            currentPuppet.transform.localScale = Vector3.one;
        }
    }

    public void StartMinigame()
    {
        isRunning = true;
        startTime = Time.time;
        if (pipeSpawner != null) pipeSpawner.BeginSpawning();
        tapRequested = false;

        UpdateHUDVisuals();
    }

    public void EndMinigame()
    {
        isRunning = false;
        if (pipeSpawner != null) pipeSpawner.StopSpawningAndFreeze();
        birdRigidbody.simulated = false;
    }

    public void PauseForGameOver()
    {
        isRunning = false;
        if (pipeSpawner != null) pipeSpawner.StopSpawningAndFreeze();
        birdRigidbody.linearVelocity = Vector2.zero;
        birdRigidbody.simulated = false;

        if (endgameModal != null)
            endgameModal.Open(EndgameDisplayMode.Defeat, score, coinsCollected);
        else
            ConfirmGameOverAndExit(coinsCollected);
    }

    public void ResumeFromRevive()
    {
        transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
        birdRigidbody.linearVelocity = Vector2.zero;
        birdRigidbody.angularVelocity = 0f;
        birdRigidbody.simulated = true;

        if (puppetRotator != null) puppetRotator.ResetRotation();

        if (pipeSpawner != null)
        {
            pipeSpawner.ClearPipesNearPlayer(transform.position.x, 4f);
            pipeSpawner.BeginSpawning();
        }

        StartCoroutine(InvulnerabilityRoutine());
        isRunning = true;
    }

    private IEnumerator InvulnerabilityRoutine()
    {
        isInvulnerable = true;
        yield return new WaitForSeconds(reviveInvulnerabilityDuration);
        isInvulnerable = false;
    }

    public void AbandonMinigame()
    {
        if (!isRunning) return;
        ConfirmGameOverAndExit(coinsCollected);
    }

    private void ConfirmGameOverAndExit(int finalCoins)
    {
        EndMinigame();
        float duration = Time.time - startTime;
        MinigameResult result = new MinigameResult(minigameID, score, finalCoins, duration, score > 0);
        OnMinigameCompleted?.Invoke(result);
    }

    private void Update()
    {
        if (!isRunning) return;

        // Cálculo cinemático de distancia relativa continua
        distanceTraveled += worldScrollSpeed * Time.deltaTime;

        if (hudView != null)
        {
            // Se actualiza el score/distancia en HUD con zero-alloc
            hudView.UpdateScore(Mathf.FloorToInt(distanceTraveled), animate: false);
        }

        if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
            tapRequested = true;

        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            tapRequested = true;
    }

    private void FixedUpdate()
    {
        if (!isRunning) return;

        Vector2 currentVelocity = birdRigidbody.linearVelocity;

        if (tapRequested)
        {
            currentVelocity.y = flapImpulse;
            tapRequested = false;
        }

        if (currentVelocity.y < maxFallSpeed)
            currentVelocity.y = maxFallSpeed;

        birdRigidbody.linearVelocity = currentVelocity;
    }

    public void AddScore(int amount)
    {
        if (!isRunning) return;
        score += amount;
    }

    // Interfaz ICollectibleCollector: recolecta monedas en partida
    public void CollectCoin(int amount)
    {
        if (!isRunning) return;
        coinsCollected += amount;

        if (hudView != null)
            hudView.UpdateCoins(coinsCollected);
    }

    private void UpdateHUDVisuals()
    {
        if (hudView == null) return;
        hudView.UpdateScore(Mathf.FloorToInt(distanceTraveled), animate: false);
        hudView.UpdateCoins(coinsCollected);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (isInvulnerable) return;
        HandleDeath();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isInvulnerable) return;
        if (other.CompareTag("KillZone")) HandleDeath();
    }

    private void HandleDeath()
    {
        if (!isRunning) return;
        PauseForGameOver();
    }
}