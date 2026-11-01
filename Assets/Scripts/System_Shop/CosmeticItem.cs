using UnityEngine;

/// <summary>
/// Definición estática (Read-Only en runtime) de un ítem cosmético.
/// Sirve como Single Source of Truth para Tienda, Armario y Puppets de Mascota.
/// </summary>
[CreateAssetMenu(fileName = "CosmeticItem_", menuName = "VirtualPet/Cosmetics/Cosmetic Item")]
public class CosmeticItem : ScriptableObject
{
    [Header("Identificación")]
    [Tooltip("ID único e inmutable (ej: 'hat_pirate_01'). Usado para el SaveSystem.")]
    [SerializeField] private string itemID;
    [SerializeField] private string displayName;
    [TextArea(2, 4)]
    [SerializeField] private string description;

    [Header("Clasificación")]
    [SerializeField] private CosmeticSlot slot;
    [SerializeField] private ItemRarity rarity;

    [Header("Economía y Tienda")]
    [SerializeField] private Sprite shopIcon;
    [SerializeField] private int price = 100;
    [SerializeField] private CurrencyType currencyType = CurrencyType.Soft;
    [SerializeField] private bool isPurchasableInShop = true;
    [Tooltip("Nivel general del jugador necesario para comprarlo.")]
    [Min(1), SerializeField] private int requiredPlayerLevel = 1;

    [Header("Sprites por Perfil de Vista (Puppet Sockets)")]
    [Tooltip("Sprite visto de frente para la Base Screen.")]
    [SerializeField] private Sprite frontSprite;
    [Tooltip("Sprite visto de lado para Minijuegos Laterales (ej: Flappy Bird).")]
    [SerializeField] private Sprite sideSprite;
    [Tooltip("Sprite visto desde arriba para Minijuegos Cenitales (ej: Laberintos).")]
    [SerializeField] private Sprite topDownSprite;

    int cachedHash = -1;
    bool isHashCached;

    // Propiedades Públicas de Lectura (Encapsulamiento Estricto)
    public string ItemID => itemID;
    public string DisplayName => displayName;
    public string Description => description;
    public CosmeticSlot Slot => slot;
    public ItemRarity Rarity => rarity;
    public Sprite ShopIcon => shopIcon;
    public int Price => price;
    public CurrencyType CurrencyType => currencyType;
    public bool IsPurchasableInShop => isPurchasableInShop;
    public int RequiredPlayerLevel => requiredPlayerLevel;

    public Sprite FrontSprite => frontSprite;
    public Sprite SideSprite => sideSprite;
    public Sprite TopDownSprite => topDownSprite;

    /// <summary>
    /// Devuelve el sprite adecuado según el perfil visual requerido por la escena.
    /// </summary>
    public Sprite GetSpriteForProfile(PuppetViewProfile profile)
    {
        switch (profile)
        {
            case PuppetViewProfile.SideView:
                return sideSprite != null ? sideSprite : frontSprite;
            case PuppetViewProfile.TopDown:
                return topDownSprite != null ? topDownSprite : frontSprite;
            case PuppetViewProfile.HeadOnly:
            case PuppetViewProfile.FullBodyUI:
            default:
                return frontSprite;
        }
    }

    /// <summary>
    /// Hash zero-allocation para comparaciones rápidas en diccionarios de persistencia.
    /// </summary>
    public int ItemIDHash
    {
        get
        {
            if (!isHashCached)
            {
                cachedHash = Animator.StringToHash(itemID);
                isHashCached = true;
            }
            return cachedHash;
        }
    }
}