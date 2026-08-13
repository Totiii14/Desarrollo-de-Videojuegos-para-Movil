/// <summary>
/// Define la ranura del cuerpo donde se equipa el cosmético.
/// Coincide con los puntos de anclaje (Sockets) del Puppet.
/// </summary>
public enum CosmeticSlot
{
    Head,       // Sombreros, Gorras, Coronas
    Eyes,       // Lentes, Antifaces
    Body,       // Camisas, Bufandas
    Back,       // Mochilas, Alas
    Skin        // Modificadores de color/textura de piel
}

/// <summary>
/// Rango de rareza para filtrado de UI, bordes en la tienda y gacha.
/// </summary>
public enum ItemRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}

/// <summary>
/// Tipo de moneda requerida para adquirir el ítem.
/// </summary>
public enum CurrencyType
{
    Soft, // Moneda básica (obtenida en minijuegos)
    Hard  // Moneda Premium (obtenida por IAP / Logros)
}