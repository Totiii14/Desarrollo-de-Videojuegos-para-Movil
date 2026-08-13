using UnityEngine;

[CreateAssetMenu(fileName = "MinigameData", menuName = "VirtualPet/Minigames/Minigame Data")]
public class MinigameData : ScriptableObject
{
    [Header("Identidad")]
    [SerializeField] private string minigameID;
    [SerializeField] private string displayName;
    [SerializeField] private Sprite icon;

    [Header("Carga de escena")]
    [Tooltip("Debe coincidir EXACTAMENTE con el nombre de la escena en Build Settings.")]
    [SerializeField] private string gameplaySceneName;

    [Header("Configuración Base")]
    [SerializeField] private bool defaultUnlockedState = true;

    [Header("Requerimiento Visual")]
    [Tooltip("Define qué perfil visual de la mascota requiere este minijuego.")]
    [SerializeField] private PuppetViewProfile requiredPuppetProfile = PuppetViewProfile.SideView;

    int cachedHash;
    bool isHashCached;

    public string MinigameID => minigameID;
    public string DisplayName => displayName;
    public Sprite Icon => icon;
    public string GameplaySceneName => gameplaySceneName;
    public bool DefaultUnlockedState => defaultUnlockedState;
    public PuppetViewProfile RequiredPuppetProfile => requiredPuppetProfile;


    public int MinigameIDHash
    {
        get
        {
            if (!isHashCached)
            {
                cachedHash = Animator.StringToHash(minigameID);
                isHashCached = true;
            }
            return cachedHash;
        }
    }
}