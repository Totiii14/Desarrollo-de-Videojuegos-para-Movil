using UnityEngine;

// Datos de un cosmético: slot, precio, nivel requerido y sus sprites
[CreateAssetMenu(fileName = "CosmeticItem_", menuName = "VirtualPet/Cosmetics/Cosmetic Item")]
public class CosmeticItem : ScriptableObject
{
    [Header("Identificación")]
    [Tooltip("ID único que no debe cambiar: lo usa el guardado")]
    [SerializeField] private string itemID;
    [SerializeField] private string displayName;
    [SerializeField] private CosmeticSlot slot;

    [Header("Tienda")]
    [SerializeField] private Sprite shopIcon;
    [SerializeField] private int price = 100;
    [Min(1), SerializeField] private int requiredPlayerLevel = 1;

    [Header("Sprites del títere")]
    [SerializeField] private Sprite frontSprite;
    [SerializeField] private Sprite sideSprite;

    public string ItemID => itemID;
    public string DisplayName => displayName;
    public CosmeticSlot Slot => slot;
    public Sprite ShopIcon => shopIcon;
    public int Price => price;
    public int RequiredPlayerLevel => requiredPlayerLevel;
    public Sprite FrontSprite => frontSprite;
    public Sprite SideSprite => sideSprite;
}
