using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[DisallowMultipleComponent]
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
    [Tooltip("Si es TRUE, vuelve al sprite original del prefab. Si es FALSE, congela el último fotograma de vuelo.")]
    [SerializeField] private bool restoreOriginalSpriteOnDeath = false;

    [Header("Configuración de Vuelo")]
    [SerializeField] private float flapImpulse = 6f;
    [SerializeField] private float maxFallSpeed = -12f;
    [SerializeField] private float reviveInvulnerabilityDuration = 2f;
    [SerializeField] private float safeClearRadiusOnRevive = 4f;

    [Header("Puntuación")]
    [SerializeField] private bool useDistanceAsMainScore = false;
    [SerializeField] private float worldScrollSpeed = 3f;

    [Header("Audio")]
    [SerializeField] private AudioClip flapSound;

    private GameObject currentPuppet;
    private SideViewCreaturePuppet puppetView;
    private string minigameID = "flappy_bird";
    private int pipesPassedScore;
    private int coinsCollected;
    private float distanceTraveled;
    private float startTime;
    private bool isRunning;
    private bool tapRequested;
    private bool isInvulnerable;

    public int CurrentScore => useDistanceAsMainScore
        ? Mathf.FloorToInt(distanceTraveled)
        : pipesPassedScore;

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
        pipesPassedScore = 0;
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

            if (currentPuppet.TryGetComponent<SideViewCreaturePuppet>(out puppetView))
            {
                puppetView.RefreshCosmetics();
                puppetView.PlayLocomotion(SideViewCreaturePuppet.LocomotionState.Fly);
            }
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

        if (puppetView != null)
            puppetView.FreezeOnDeath(restoreOriginalSpriteOnDeath);
    }



    public void PauseForGameOver()
    {
        if (!isRunning) return;
        isRunning = false;

        if (pipeSpawner != null) pipeSpawner.StopSpawningAndFreeze();
        birdRigidbody.linearVelocity = Vector2.zero;
        birdRigidbody.simulated = false;

        if (puppetView != null)
            puppetView.FreezeOnDeath(restoreOriginalSpriteOnDeath);

        int finalScore = CurrentScore;

        if (endgameModal != null)
            endgameModal.Open(EndgameDisplayMode.Defeat, finalScore, coinsCollected);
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
            pipeSpawner.ClearPipesNearPlayer(transform.position.x, safeClearRadiusOnRevive);
            pipeSpawner.BeginSpawning();
        }

        if (puppetView != null)
            puppetView.PlayLocomotion(SideViewCreaturePuppet.LocomotionState.Jump, forceRestart: true);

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

        EndMinigame();

        if (endgameModal != null)
            endgameModal.ResetState();

        ConfirmGameOverAndExit(coinsCollected);
    }

    private void ConfirmGameOverAndExit(int finalCoins)
    {
        EndMinigame();
        float duration = Time.time - startTime;
        int finalScore = CurrentScore;
        MinigameResult result = new MinigameResult(minigameID, finalScore, finalCoins, duration, finalScore > 0);
        OnMinigameCompleted?.Invoke(result);
    }

    private void Update()
    {
        if (!isRunning) return;

        if (useDistanceAsMainScore)
        {
            distanceTraveled += worldScrollSpeed * Time.deltaTime;
            if (hudView != null)
                hudView.UpdateScore(CurrentScore, animate: false);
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
            if (flapSound != null) AudioManager.Play(flapSound);

            // Batido de alas reactivo e instantáneo al impulso
            if (puppetView != null)
                puppetView.PlayLocomotion(SideViewCreaturePuppet.LocomotionState.Fly, forceRestart: true);

            tapRequested = false;
        }

        if (currentVelocity.y < maxFallSpeed)
            currentVelocity.y = maxFallSpeed;

        birdRigidbody.linearVelocity = currentVelocity;
    }



    public void AddScore(int amount)
    {
        if (!isRunning) return;
        pipesPassedScore += amount;

        if (!useDistanceAsMainScore && hudView != null)
            hudView.UpdateScore(pipesPassedScore, animate: true);
    }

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
        hudView.UpdateScore(CurrentScore, animate: false);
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