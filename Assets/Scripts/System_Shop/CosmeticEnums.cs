// Define la parte del cuerpo donde se equipa el cosmético.
// Coincide con los Sockets del Puppet.
public enum CosmeticSlot
{
    Head,       // Sombreros, Gorras, Coronas
    Eyes,       // Lentes, Antifaces
    Body,       // Camisas, Bufandas
    Back,       // Mochilas, Alas
    Skin        // Modificadores de color/textura de piel
}

// Rango de rareza
public enum ItemRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}

// Tipo de moneda requerida
public enum CurrencyType
{
    Soft, // Moneda básica
    Hard  // Moneda Premium
}