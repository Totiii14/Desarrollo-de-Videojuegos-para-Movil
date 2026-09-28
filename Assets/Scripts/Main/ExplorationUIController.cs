using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ExplorationUIController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private CreatureCollectionManager collection;
    [SerializeField] private EconomyManager economy;
    [SerializeField] private Button searchButton;
    [SerializeField] private TMP_Text resultText;

    public int SearchReward = 10;

    void Start()
    {
        searchButton.onClick.AddListener(OnSearch);
    }

    void OnSearch()
    {
        bool found = collection.TryUnlockNext();
        economy.Add(SearchReward);
        resultText.text = found ? $"¡Encontraste una criatura nueva! (+{SearchReward} plata)" : $"No hay mas criaturas para encontrar por ahora. (+{SearchReward} monedas)";
    }
}
