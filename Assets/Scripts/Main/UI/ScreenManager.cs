using UnityEngine;

// Cambia entre las pantallas de exploración y tienda: muestra una y esconde la otra.
// Los botones de la escena llaman a ShowExploration o ShowShop.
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
