using System;
using UnityEngine;

/// <summary>
/// Observable global estático de bajo costo. 
/// Auto-gestionado por el motor: no requiere inicialización manual desde otros scripts.
/// </summary>
public class ScreenChangeWatcher : MonoBehaviour
{
    public static event Action OnScreenChanged;

    private static ScreenChangeWatcher _instance;
    private int _lastWidth;
    private int _lastHeight;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (_instance != null) return;

        var go = new GameObject("~ScreenChangeWatcher");
        _instance = go.AddComponent<ScreenChangeWatcher>();
        DontDestroyOnLoad(go);
    }

    private void Awake()
    {
        _lastWidth = Screen.width;
        _lastHeight = Screen.height;
    }

    private void Update()
    {
        if (Screen.width != _lastWidth || Screen.height != _lastHeight)
        {
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            OnScreenChanged?.Invoke();
        }
    }
}