using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ExplorationUIController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private CreatureCollectionManager collection;
    [SerializeField] private Button searchButton;
    [SerializeField] private TMP_Text resultText;

    void Start()
    {
        searchButton.onClick.AddListener(OnSearch);
    }

    void OnSearch()
    {
        bool found = collection.TryUnlockNext();
        resultText.text = found
            ? "¡Encontraste una criatura nueva!"
            : "No hay más criaturas para encontrar por ahora.";
    }
}
