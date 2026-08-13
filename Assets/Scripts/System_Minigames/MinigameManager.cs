using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using DG.Tweening;

public class MinigameManager : MonoBehaviour
{
    public static MinigameManager Instance { get; private set; }

    public static event Action<MinigameResult> OnAnyMinigameCompleted;

    [Header("Referencias de Base")]
    [SerializeField] private GameObject baseCanvasRoot, baseObjects;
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


        DOTween.SetTweensCapacity(50, 20);
        DOTween.defaultRecyclable = true;
    }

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
        if (baseObjects != null) baseObjects.SetActive(false);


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

        if (activeController == null)
        {
            Debug.LogError("[MinigameManager] La escena cargada no registró ningún IMinigameController.");
            AbortAndReturnToBase();
            yield break;
        }

        activeController.OnMinigameCompleted += HandleMinigameCompleted;

        // Selección dinámica de marioneta según el perfil requerido por el minijuego
        GameObject puppetPrefab = null;
        if (activeCreature != null && activeCreature.Species != null)
        {
            PuppetViewProfile requestedProfile = activeData.RequiredPuppetProfile;
            puppetPrefab = activeCreature.Species.GetPuppetPrefab(requestedProfile);
        }

        MinigameInitData initData = new MinigameInitData(activeData.MinigameID, 1f, puppetPrefab);
        activeController.Initialize(initData);
        activeController.StartMinigame();

        isBusy = false;
    }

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
        if (baseObjects != null) baseObjects.SetActive(true);

    }
}