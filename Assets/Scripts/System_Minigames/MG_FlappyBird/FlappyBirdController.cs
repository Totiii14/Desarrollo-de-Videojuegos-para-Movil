using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class FlappyBirdController : MonoBehaviour, IMinigameController
{
    public event Action<MinigameResult> OnMinigameCompleted;

    [SerializeField] private Transform visualPivot; // Un GameObject vacío hijo del Rigidbody
    private GameObject currentPuppet;

    [Header("Configuración de vuelo")]
    [SerializeField] private float flapImpulse = 6f;
    [SerializeField] private float maxFallSpeed = -12f;
    [SerializeField] private Rigidbody2D birdRigidbody;

    [Header("Referencias")]
    [SerializeField] private PipeSpawner pipeSpawner;

    string minigameID;
    int score;
    float startTime;
    bool isRunning;
    bool wantsToFlap; // Bandera de sincronización Input-Físicas

    void Awake()
    {
        if (birdRigidbody == null) birdRigidbody = GetComponent<Rigidbody2D>();

        if (MinigameManager.Instance != null)
            MinigameManager.Instance.RegisterController(this);
        else
            Debug.LogError("[FlappyBirdController] No se encontró MinigameManager.Instance al registrar.");
    }

    public void Initialize(MinigameInitData data)
    {

        minigameID = data.MinigameID;
        score = 0;
        isRunning = false;
        wantsToFlap = false;

        birdRigidbody.linearVelocity = Vector2.zero;
        birdRigidbody.angularVelocity = 0f;
        birdRigidbody.simulated = true;

        if (data.VisualPuppetPrefab != null)
        {
            Debug.Log(data.VisualPuppetPrefab.name);
            Transform targetPivot = visualPivot != null ? visualPivot : transform;

            if (currentPuppet != null) Destroy(currentPuppet);

            currentPuppet = Instantiate(data.VisualPuppetPrefab, targetPivot);
            currentPuppet.transform.localPosition = Vector3.zero;
            currentPuppet.transform.localRotation = Quaternion.identity;
            currentPuppet.transform.localScale = Vector3.one;

        }
        else
        {
            Debug.LogWarning("[FlappyBirdController] Se recibió VisualPuppetPrefab nulo. Verifica que la especie tenga asignado el prefab.");
        }
    }

    public void StartMinigame()
    {
        isRunning = true;
        startTime = Time.time;
        if (pipeSpawner != null) pipeSpawner.BeginSpawning();
    }

    public void EndMinigame()
    {
        isRunning = false;
        if (pipeSpawner != null) pipeSpawner.StopSpawningAndFreeze();
        birdRigidbody.simulated = false; // Congela al pájaro instantáneamente
    }

    void Update()
    {
        if (!isRunning) return;

        // Lectura de Input unificada (Mouse y Touch) optimizada para el New Input System
        if (Pointer.current != null && Pointer.current.press.wasPressedThisFrame)
        {
            wantsToFlap = true;
        }
    }

    // La modificación de velocidades SIEMPRE se hace en FixedUpdate.
    void FixedUpdate()
    {
        if (!isRunning) return;

        Vector2 currentVelocity = birdRigidbody.linearVelocity;

        if (wantsToFlap)
        {
            currentVelocity.y = flapImpulse;
            wantsToFlap = false;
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

    void OnCollisionEnter2D(Collision2D collision) => HandleDeath();

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("KillZone")) HandleDeath();
    }

    void HandleDeath()
    {
        if (!isRunning) return;
        EndMinigame(); // Ejecuta el frenado físico del mundo ANTES de disparar el evento.

        float duration = Time.time - startTime;
        MinigameResult result = new MinigameResult(minigameID, score, duration, score > 0);
        OnMinigameCompleted?.Invoke(result);
    }
}