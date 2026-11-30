using UnityEngine;

// Los datos de una comida: su nombre, cuánto cuesta en la tienda,
// desde qué nivel del jugador se puede comprar y su ícono.
[CreateAssetMenu(fileName = "NewFoodType", menuName = "Criaturas/Tipo de Comida")]
public class FoodType : ScriptableObject
{
    public string foodName = "Food";
    public int price = 10;

    [Header("Progresión")]
    [Min(1)] public int requiredPlayerLevel = 1;

    [Header("Visual")]
    public Sprite icon;
}
