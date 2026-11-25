using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using DG.Tweening;

[DisallowMultipleComponent]
public class MinigameManager : MonoBehaviour
{
    public static MinigameManager Instance { get; private set; }

    public static event Action<MinigameResult> OnAnyMinigameCompleted;

    [Header("Referencias de Base")]
    [SerializeField] private GameObject baseCanvasRoot;
    [SerializeField] private GameObject baseObjects;
    [SerializeField] private Creature activeCreature;

    private IMinigameController activeController;
    private MinigameData activeData;
    private string activeSceneName;
    private Scene loadedSceneInstance;
    private bool isBusy;
    private bool replayRequested;

    private void Awake()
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
            Debug.LogWarning("[MinigameManager] Transición en curso, se ignora la petición.");
            return;
        }
        if (data == null || !data.DefaultUnlockedState)
        {
            Debug.LogWarning("[MinigameManager] Minijuego nulo o bloqueado.");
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

    private IEnumerator LoadMinigameRoutine()
    {
        activeController = null;

        AsyncOperation loadOp = SceneManager.LoadSceneAsync(activeSceneName, LoadSceneMode.Additive);
        if (loadOp == null)
        {
            Debug.LogError($"[MinigameManager] Falló LoadSceneAsync para: {activeSceneName}");
            AbortAndReturnToBase();
            yield break;
        }

        while (!loadOp.isDone)
            yield return null;

        loadedSceneInstance = SceneManager.GetSceneByName(activeSceneName);

        // Fallback defensivo si el controlador no se registró en Awake
        if (activeController == null)
        {
            GameObject[] rootObjects = loadedSceneInstance.GetRootGameObjects();
            for (int i = 0; i < rootObjects.Length; i++)
            {
                activeController = rootObjects[i].GetComponentInChildren<IMinigameController>();
                if (activeController != null) break;
            }
        }

        if (activeController == null)
        {
            Debug.LogError($"[MinigameManager] La escena {activeSceneName} no posee ningún IMinigameController.");
            AbortAndReturnToBase();
            yield break;
        }

        activeController.OnMinigameCompleted += HandleMinigameCompleted;

        // Inyección de Puppet
        GameObject puppetPrefab = null;
        if (activeCreature != null && activeCreature.Species != null)
        {
            PuppetViewProfile requestedProfile = activeData.RequiredPuppetProfile;
            puppetPrefab = activeCreature.Species.GetPuppetPrefab(requestedProfile);
        }

        try
        {
            MinigameInitData initData = new MinigameInitData(activeData.MinigameID, 1f, puppetPrefab);
            activeController.Initialize(initData);
            activeController.StartMinigame();
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            AbortAndReturnToBase();
            yield break;
        }
        finally
        {
            isBusy = false;
        }
    }

    /// <summary>
    /// Pide que, al terminar la partida actual, se vuelva a cargar el mismo minijuego desde cero
    /// en vez de volver a la habitación. Las recompensas de la partida se entregan igual.
    /// </summary>
    public void RequestReplay()
    {
        if (activeData != null) replayRequested = true;
    }

    public void RegisterController(IMinigameController controller)
    {
        activeController = controller;
    }

    private void HandleMinigameCompleted(MinigameResult result)
    {
        if (activeController != null)
        {
            activeController.OnMinigameCompleted -= HandleMinigameCompleted;
            activeController.EndMinigame();
        }

        Debug.Log($"[MinigameManager] Partida finalizada -> ID: {result.MinigameID} | Score: {result.FinalScore} | Monedas: {result.CoinsCollected}");

        OnAnyMinigameCompleted?.Invoke(result);

        StartCoroutine(UnloadMinigameRoutine());
    }

    private IEnumerator UnloadMinigameRoutine()
    {
        isBusy = true;

        if (loadedSceneInstance.IsValid() && loadedSceneInstance.isLoaded)
        {
            AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(loadedSceneInstance);
            while (unloadOp != null && !unloadOp.isDone)
                yield return null;
        }
        else
        {
            // Intento por nombre si el struct de escena se invalidó
            Scene sceneByName = SceneManager.GetSceneByName(activeSceneName);
            if (sceneByName.IsValid() && sceneByName.isLoaded)
            {
                AsyncOperation unloadOp = SceneManager.UnloadSceneAsync(sceneByName);
                while (unloadOp != null && !unloadOp.isDone)
                    yield return null;
            }
            else
            {
                Debug.LogWarning($"[MinigameManager] Escena '{activeSceneName}' no estaba cargada para descargar.");
            }
        }

        MinigameData replayData = replayRequested ? activeData : null;
        replayRequested = false;

        ClearActiveState();
        isBusy = false;

        if (replayData != null)
            LaunchMinigame(replayData);   // la base sigue oculta, se recarga la escena de cero
        else
            ReturnToBase();
    }

    private void AbortAndReturnToBase()
    {
        replayRequested = false;
        ClearActiveState();
        ReturnToBase();
        isBusy = false;
    }

    private void ClearActiveState()
    {
        activeController = null;
        activeData = null;
        activeSceneName = null;
        loadedSceneInstance = default;
    }

    private void ReturnToBase()
    {
        if (baseCanvasRoot != null) baseCanvasRoot.SetActive(true);
        if (baseObjects != null) baseObjects.SetActive(true);
    }
}