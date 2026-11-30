using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

// Detecta caricias sobre la mascota, con el dedo o con el mouse.
// Tocarla ya cuenta como una caricia, y arrastrar por encima suma una nueva cada cierta distancia,
// siempre respetando un cooldown entre una y otra.
public class CreatureTouchHandler : MonoBehaviour
{
    private static CreatureTouchHandler instance;

    [Header("Referencias")]
    [SerializeField] private Creature targetCreature;
    [SerializeField] private Collider2D creatureCollider;

    [Header("Configuración de Caricia")]
    [SerializeField] private float strokeDistanceThreshold = 50f;
    [SerializeField] private float petCooldown = 0.35f;

    private Camera mainCam;
    private bool isStroking;
    private Vector2 lastPointerPos;
    private float strokeDistance;
    private float lastPetTime;

    // Guarda la instancia para la consulta estática y busca la cámara
    void Awake()
    {
        instance = this;
        mainCam = Camera.main;
    }

    void OnEnable() => EnhancedTouchSupport.Enable();
    void OnDisable() => EnhancedTouchSupport.Disable();

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // Le permite al carrusel de habitaciones saber si el dedo está sobre la mascota,
    // para no cambiar de habitación mientras la acaricias
    public static bool IsPointerOverCreature(Vector2 screenPosition)
    {
        return instance != null && instance.CheckHit(screenPosition);
    }

    // Lee el toque (celular) o el mouse (editor) y los pasa a la misma lógica de caricia
    void Update()
    {
        if (Touch.activeTouches.Count > 0)
        {
            Touch touch = Touch.activeTouches[0];
            switch (touch.phase)
            {
                case TouchPhase.Began: BeginStroke(touch.screenPosition); break;
                case TouchPhase.Moved: ContinueStroke(touch.screenPosition); break;
                case TouchPhase.Ended:
                case TouchPhase.Canceled: isStroking = false; break;
            }
            return;
        }

        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            isStroking = false;
            return;
        }

        Vector2 mousePos = mouse.position.ReadValue();
        if (mouse.leftButton.wasPressedThisFrame) BeginStroke(mousePos);
        else if (mouse.leftButton.isPressed) ContinueStroke(mousePos);
        else isStroking = false;
    }

    // Arranca una caricia si el toque cae sobre la mascota (el primer toque ya cuenta)
    void BeginStroke(Vector2 screenPos)
    {
        if (!CheckHit(screenPos)) return;

        isStroking = true;
        lastPointerPos = screenPos;
        strokeDistance = 0f;
        TryPet();
    }

    // Va sumando lo que se arrastra; al llegar al umbral cuenta otra caricia.
    // Si el dedo se sale de la mascota, la caricia se corta.
    void ContinueStroke(Vector2 screenPos)
    {
        if (!isStroking) return;

        if (!CheckHit(screenPos))
        {
            isStroking = false;
            return;
        }

        strokeDistance += Vector2.Distance(screenPos, lastPointerPos);
        lastPointerPos = screenPos;

        if (strokeDistance >= strokeDistanceThreshold)
        {
            TryPet();
            strokeDistance = 0f;
        }
    }

    // Acaricia a la mascota si ya pasó el cooldown
    void TryPet()
    {
        if (targetCreature == null || Time.time - lastPetTime < petCooldown) return;

        lastPetTime = Time.time;
        targetCreature.Pet();
    }

    // ¿Esta posición de la pantalla cae sobre el collider de la mascota?
    // Primero prueba con un raycast y, si no pega, proyecta el punto al plano de la mascota.
    bool CheckHit(Vector2 screenPos)
    {
        if (mainCam == null) mainCam = Camera.main;
        if (mainCam == null || creatureCollider == null || !creatureCollider.enabled) return false;

        Ray ray = mainCam.ScreenPointToRay(screenPos);
        RaycastHit2D hit = Physics2D.GetRayIntersection(ray, Mathf.Infinity);
        if (hit.collider != null && (hit.collider == creatureCollider || hit.collider.transform.IsChildOf(transform)))
            return true;

        float planeZ = creatureCollider.transform.position.z - mainCam.transform.position.z;
        Vector3 worldPoint = mainCam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, planeZ));
        return creatureCollider.OverlapPoint(worldPoint);
    }
}
