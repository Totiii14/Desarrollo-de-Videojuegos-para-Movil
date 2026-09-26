using UnityEngine;

public class ScreenManager : MonoBehaviour
{
    [Header("Pantallas")]
    //[SerializeField] private GameObject baseScreen;
    [SerializeField] private GameObject collectionScreen;
    [SerializeField] private GameObject explorationScreen;
    [SerializeField] private GameObject shopScreen;

    void Start()
    {
        //ShowBase();
    }

    //public void ShowBase() => Show(baseScreen);
    public void ShowCollection() => Show(collectionScreen);
    public void ShowExploration() => Show(explorationScreen);
    public void ShowShop() => Show(shopScreen);

    void Show(GameObject target)
    {
        //baseScreen.SetActive(target == baseScreen);
        collectionScreen.SetActive(target == collectionScreen);
        explorationScreen.SetActive(target == explorationScreen);
        shopScreen.SetActive(target == shopScreen);
    }
}
