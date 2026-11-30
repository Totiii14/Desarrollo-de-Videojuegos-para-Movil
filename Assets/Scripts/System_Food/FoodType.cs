using UnityEngine;

// Los datos de una comida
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
