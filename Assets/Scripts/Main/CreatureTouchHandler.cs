using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

public class CreatureTouchHandler : MonoBehaviour
{
    private static CreatureTouchHandler instance;

    [Header("Referencias")]
    [SerializeField] private Creature targetCreature;
    [SerializeField] private Collider2D creatureCollider;

    [Header("Configuración de Caricia")]
    [Tooltip("Distancia mínima acumulada para registrar caricia continua")]
    [SerializeField] private float strokeDistanceThreshold = 50f;
    [SerializeField] private float petCooldown = 0.35f;

    private Camera mainCam;
    private bool isTouchingMe;
    private Vector2 lastTouchPos;
    private float currentStrokeDistance;
    private float lastPetTime;

    void Awake()
    {
        instance = this;
        mainCam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();

        RefreshReferences();
    }

    void OnEnable()
    {
        EnhancedTouchSupport.Enable();
    }

    void OnDisable()
    {
        EnhancedTouchSupport.Disable();
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public void RefreshReferences()
    {
        if (creatureCollider == null)
            creatureCollider = GetComponentInChildren<Collider2D>();

        if (targetCreature == null)
            targetCreature = GetComponentInParent<Creature>();
        if (targetCreature == null)
            targetCreature = GetComponent<Creature>();
    }

    /// <summary>
    /// Consulta global para que el carrusel sepa si el puntero está sobre la mascota.
    /// </summary>
    public static bool IsPointerOverCreature(Vector2 screenPosition)
    {
        if (instance == null) return false;
        return instance.CheckHit(screenPosition);
    }

    void Update()
    {
        HandleTouchInput();
        HandleMouseInput();
    }

    // --- ENTRADA MOBILE (TOUCH) ---
    private void HandleTouchInput()
    {
        if (Touch.activeTouches.Count == 0)
        {
            isTouchingMe = false;
            return;
        }

        Touch touch = Touch.activeTouches[0];
        Vector2 screenPos = touch.screenPosition;

        switch (touch.phase)
        {
            case TouchPhase.Began:
                if (CheckHit(screenPos))
                {
                    isTouchingMe = true;
                    lastTouchPos = screenPos;
                    currentStrokeDistance = 0f;
                    TryTriggerPet(); // Feedback instantáneo al primer toque
                }
                break;

            case TouchPhase.Moved:
                if (isTouchingMe)
                {
                    if (CheckHit(screenPos))
                    {
                        float delta = Vector2.Distance(screenPos, lastTouchPos);
                        currentStrokeDistance += delta;
                        lastTouchPos = screenPos;

                        if (currentStrokeDistance >= strokeDistanceThreshold)
                        {
                            TryTriggerPet(); // Caricia continua
                            currentStrokeDistance = 0f;
                        }
                    }
                    else
                    {
                        isTouchingMe = false;
                    }
                }
                break;

            case TouchPhase.Ended:
            case TouchPhase.Canceled:
                isTouchingMe = false;
                break;
        }
    }

    // --- ENTRADA PC / EDITOR (MOUSE) ---
    private void HandleMouseInput()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 mousePos = mouse.position.ReadValue();

        if (mouse.leftButton.wasPressedThisFrame)
        {
            if (CheckHit(mousePos))
            {
                isTouchingMe = true;
                lastTouchPos = mousePos;
                currentStrokeDistance = 0f;
                TryTriggerPet(); // Feedback instantáneo al hacer clic
            }
        }
        else if (isTouchingMe && mouse.leftButton.isPressed)
        {
            if (CheckHit(mousePos))
            {
                float delta = Vector2.Distance(mousePos, lastTouchPos);
                currentStrokeDistance += delta;
                lastTouchPos = mousePos;

                if (currentStrokeDistance >= strokeDistanceThreshold)
                {
                    TryTriggerPet(); // Caricia continua con mouse
                    currentStrokeDistance = 0f;
                }
            }
            else
            {
                isTouchingMe = false;
            }
        }
        else if (mouse.leftButton.wasReleasedThisFrame)
        {
            isTouchingMe = false;
        }
    }

    private void TryTriggerPet()
    {
        if (Time.time - lastPetTime < petCooldown) return;

        lastPetTime = Time.time;

        if (targetCreature != null)
        {
            targetCreature.Pet();
        }
        else
        {
            Debug.Log("<color=green>[Petting]</color> Caricia detectada pero targetCreature es null.");
        }
    }

    public bool CheckHit(Vector2 screenPos)
    {
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null) return false;

        // Auto-recuperación si el collider se instanció después
        if (creatureCollider == null)
            creatureCollider = GetComponentInChildren<Collider2D>();

        if (creatureCollider == null || !creatureCollider.enabled) return false;

        // Proyección mediante Raycast 2D (funciona 100% con Triggers y cualquier cámara)
        Ray ray = mainCam.ScreenPointToRay(screenPos);
        RaycastHit2D hit = Physics2D.GetRayIntersection(ray, Mathf.Infinity);

        if (hit.collider != null && (hit.collider == creatureCollider || hit.collider.transform.IsChildOf(transform)))
        {
            return true;
        }

        // Fallback matemático por coordenadas directas
        float planeZ = creatureCollider.transform.position.z - mainCam.transform.position.z;
        Vector3 worldPoint = mainCam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, planeZ));
        return creatureCollider.OverlapPoint((Vector2)worldPoint);
    }
}