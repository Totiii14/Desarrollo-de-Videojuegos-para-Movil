using UnityEngine;

[CreateAssetMenu(fileName = "NewFoodType", menuName = "Criaturas/Tipo de Comida")]
public class FoodType : ScriptableObject
{
    public string foodName = "Comida";
    public int price = 10;
    public float nutritionValue = 20f;

    [Header("Progresión")]
    [Min(1)] public int requiredPlayerLevel = 1;

    [Header("Visual")]
    public Sprite icon;
}
