using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class FlappyBirdController : MonoBehaviour, IMinigameController, ICollectibleCollector
{
    public event Action<MinigameResult> OnMinigameCompleted;

    [SerializeField] private Transform visualPivot;
    [SerializeField] private PuppetRotator2D puppetRotator;
    private GameObject currentPuppet;

    [Header("Configuración de vuelo")]
    [SerializeField] private float flapImpulse = 6f;
    [SerializeField] private float maxFallSpeed = -12f;
    [SerializeField] private Rigidbody2D birdRigidbody;

    [Header("Referencias")]
    [SerializeField] private PipeSpawner pipeSpawner;

    string minigameID;
    int score;
    int coinsCollected; // NUEVO
    float startTime;
    bool isRunning;
    bool wantsToFlap;
    private bool tapRequested;

    void Awake()
    {
        if (birdRigidbody == null) birdRigidbody = GetComponent<Rigidbody2D>();

        if (MinigameManager.Instance != null)
            MinigameManager.Instance.RegisterController(this);

    }

    public void Initialize(MinigameInitData data)
    {
        minigameID = data.MinigameID;
        score = 0;
        coinsCollected = 0; // Reseteo
        isRunning = false;
        wantsToFlap = false;

        birdRigidbody.linearVelocity = Vector2.zero;
        birdRigidbody.angularVelocity = 0f;
        birdRigidbody.simulated = true;

        if (puppetRotator != null) puppetRotator.ResetRotation();

        // Instanciación de Marioneta Visual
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
    }

    public void EndMinigame()
    {
        isRunning = false;
        if (pipeSpawner != null) pipeSpawner.StopSpawningAndFreeze();
        birdRigidbody.simulated = false;
    }








    void Update()
    {
        if (!isRunning) return;

        // Capturamos cualquier presión ocurrida en este frame, sin importar cuántas veces se pulse
        if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
        {
            tapRequested = true;
        }

        // Fallback robusto para teclado por si se usa Spacebar en PC
        if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            tapRequested = true;
        }
    }




    void FixedUpdate()
    {
        if (!isRunning) return;

        Vector2 currentVelocity = birdRigidbody.linearVelocity;

        // Si hubo al menos un toque registrado en el ciclo físico anterior, aleteamos
        if (tapRequested || wantsToFlap)
        {
            currentVelocity.y = flapImpulse;
            tapRequested = false;   // Consumimos el tap
            wantsToFlap = false;    // Limpiamos la bandera auxiliar
        }

        if (currentVelocity.y < maxFallSpeed)
        {
            currentVelocity.y = maxFallSpeed;
        }

        birdRigidbody.linearVelocity = currentVelocity;
    }







    public void AddScore(int amount)
    {
        if (!isRunning) return;
        score += amount;
    }

    // IMPLEMENTACIÓN DE ICollectibleCollector
    public void CollectCoin(int amount)
    {
        if (!isRunning) return;
        coinsCollected += amount;
    }

    void OnCollisionEnter2D(Collision2D collision) => HandleDeath();

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("KillZone")) HandleDeath();
    }

    void HandleDeath()
    {
        if (!isRunning) return;
        EndMinigame();

        float duration = Time.time - startTime;

        // Enviamos el resultado con Score Y Monedas Recolectadas
        MinigameResult result = new MinigameResult(minigameID, score, coinsCollected, duration, score > 0);
        OnMinigameCompleted?.Invoke(result);
    }
}