using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Orquesta el ciclo de vida completo de un minijuego:
/// 1) Oculta la Base -> 2) Carga la escena de gameplay de forma ADITIVA
/// 3) Espera a que el controlador se auto-registre -> 4) Se suscribe a su resultado
/// 5) Al completarse, descarga la escena de forma asíncrona y restaura la Base.
///
/// IMPORTANTE: este manager NUNCA hace GameObject.Find ni FindObjectOfType para
/// localizar al controlador del minijuego. En su lugar, el propio controlador se
/// auto-registra (RegisterController) durante su Awake/Start, evitando búsquedas
/// costosas y acoplamiento a jerarquías concretas de escena.
/// </summary>
public class MinigameManager : MonoBehaviour
{
    public static MinigameManager Instance { get; private set; }

    /// <summary>Evento global (no ligado a un minijuego concreto) para que sistemas
    /// externos -inventario, economía, afinidad de la criatura- reaccionen a
    /// CUALQUIER resultado sin que este manager los conozca (ver MinigameRewardsBridge).</summary>
    public static event Action<MinigameResult> OnAnyMinigameCompleted;

    [Header("Referencias de Base")]
    [SerializeField] private GameObject baseCanvasRoot;
    [SerializeField] private Creature activeCreature;

    IMinigameController activeController;
    MinigameData activeData;
    string activeSceneName;
    bool isBusy;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>Punto de entrada único desde la UI de selección.</summary>
    public void LaunchMinigame(MinigameData data)
    {
        if (isBusy)
        {
            Debug.LogWarning("[MinigameManager] Ya hay una carga/partida en curso, se ignora la petición.");
            return;
        }
        if (data == null || data.DefaultUnlockedState == false)
        {
            Debug.LogWarning("[MinigameManager] Minijuego nulo o bloqueado, no se puede lanzar.");
            return;
        }
        if (string.IsNullOrEmpty(data.GameplaySceneName))
        {
            Debug.LogError("[MinigameManager] MinigameData sin GameplaySceneName asignado.");
            return;
        }

        isBusy = true;
        activeData = data;
        activeSceneName = data.GameplaySceneName;

        if (baseCanvasRoot != null) baseCanvasRoot.SetActive(false);

        StartCoroutine(LoadMinigameRoutine());
    }

    IEnumerator LoadMinigameRoutine()
    {
        AsyncOperation loadOp = SceneManager.LoadSceneAsync(activeSceneName, LoadSceneMode.Additive);
        if (loadOp == null)
        {
            Debug.LogError("[MinigameManager] SceneManager no pudo iniciar la carga de la escena solicitada.");
            AbortAndReturnToBase();
            yield break;
        }

        while (!loadOp.isDone) yield return null;

        // El controlador raíz de la escena recién cargada debe haberse registrado
        // en su propio Awake/Start (ver FlappyBirdController.Awake).
        if (activeController == null)
        {
            Debug.LogError("[MinigameManager] La escena cargada no registró ningún IMinigameController.");
            AbortAndReturnToBase();
            yield break;
        }

        activeController.OnMinigameCompleted += HandleMinigameCompleted;

        GameObject puppetPrefab = null;
        if (activeCreature != null && activeCreature.Species != null)
        {
            puppetPrefab = activeCreature.Species.minigamePuppetPrefab;
        }

        // Se pasa la marioneta visual en el payload de inicialización
        MinigameInitData initData = new MinigameInitData(activeData.MinigameID, 1f, puppetPrefab);
        activeController.Initialize(initData);
        activeController.StartMinigame();


        isBusy = false;
    }

    /// <summary>
    /// Llamado por el controlador del minijuego (típicamente en su propio Awake)
    /// para registrarse ante el manager sin necesidad de búsquedas en la escena.
    /// </summary>
    public void RegisterController(IMinigameController controller)
    {
        activeController = controller;
    }

    void HandleMinigameCompleted(MinigameResult result)
    {
        if (activeController != null)
        {
            activeController.OnMinigameCompleted -= HandleMinigameCompleted;
            activeController.EndMinigame();
        }

        // Debug.Log defensivo: se ejecuta una única vez al finalizar la partida,
        // fuera de cualquier hot path (no está en Update/FixedUpdate).
        Debug.Log($"[MinigameManager] Resultado -> ID: {result.MinigameID} | Score: {result.FinalScore} | " +
                  $"Duración: {result.DurationInSeconds:F1}s | Éxito: {result.WasSuccess}");

        OnAnyMinigameCompleted?.Invoke(result);

        StartCoroutine(UnloadMinigameRoutine());
    }

    IEnumerator UnloadMinigameRoutine()
    {
        isBusy = true;
        Scene scene = SceneManager.GetSceneByName(activeSceneName);

        if (scene.IsValid() && scene.isLoaded)
        {
            AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(scene);
            while (unloadOp != null && !unloadOp.isDone) yield return null;
        }
        else
        {
            Debug.LogWarning("[MinigameManager] La escena a descargar ya no era válida/estaba cargada.");
        }

        ClearActiveState();
        ReturnToBase();
        isBusy = false;
    }

    void AbortAndReturnToBase()
    {
        ClearActiveState();
        ReturnToBase();
        isBusy = false;
    }

    void ClearActiveState()
    {
        activeController = null;
        activeData = null;
        activeSceneName = null;
    }

    void ReturnToBase()
    {
        if (baseCanvasRoot != null) baseCanvasRoot.SetActive(true);
    }
}