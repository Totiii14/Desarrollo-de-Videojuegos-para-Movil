using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Referencias")]
    [SerializeField] private AudioSource sfxSource;

    [Header("Volumen")]
    [Range(0f, 1f)] [SerializeField] private float volume = 1f;

    [Header("UI")]
    [SerializeField] private AudioClip buttonClick;

    readonly Dictionary<AudioClip, float> busyUntil = new Dictionary<AudioClip, float>();

    public float Volume
    {
        get => volume;
        set => volume = Mathf.Clamp01(value);
    }

    public static void Play(AudioClip clip, float volumeScale = 1f, bool overlap = true)
    {
        if (Instance == null) return;

        if (clip == null) return;

        float now = Time.unscaledTime;
        if (!overlap && Instance.busyUntil.TryGetValue(clip, out float until) && now < until) return;

        Instance.busyUntil[clip] = now + clip.length;
        Instance.sfxSource.PlayOneShot(clip, Instance.volume * volumeScale);
    }

    void Awake()
    {
        Instance = this;

        if (sfxSource == null) 
            sfxSource = GetComponent<AudioSource>();

        sfxSource.playOnAwake = false;

        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    void Start()
    {
        int hooked = HookButtons();
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;

        if (Instance == this) 
            Instance = null;
    }

    void HandleSceneLoaded(Scene scene, LoadSceneMode mode) => HookButtons();

    public int HookButtons()
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        foreach (Button button in buttons)
        {
            button.onClick.RemoveListener(PlayClick);
            button.onClick.AddListener(PlayClick);
        }

        return buttons.Length;
    }

    void PlayClick() => Play(buttonClick);
}
