using UnityEngine;

// Cambia entre las pantallas de exploración y tienda
public class ScreenManager : MonoBehaviour
{
    [Header("Pantallas")]
    [SerializeField] private GameObject explorationScreen;
    [SerializeField] private GameObject shopScreen;

    public void ShowExploration() => Show(explorationScreen);
    public void ShowShop() => Show(shopScreen);

    void Show(GameObject target)
    {
        explorationScreen.SetActive(target == explorationScreen);
        shopScreen.SetActive(target == shopScreen);
    }
}
