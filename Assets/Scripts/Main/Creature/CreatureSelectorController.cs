using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Cambio de mascota
public class CreatureSelectorController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private CreatureCollectionManager collection;
    [SerializeField] private Creature creature;

    [Header("UI")]
    [SerializeField] private TMP_Text nameLabel;
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;

    int activeIndex = -1;

    public int ActiveIndex => activeIndex;

    void Start()
    {
        previousButton.onClick.AddListener(() => Move(-1)); // Conecta los botones
        nextButton.onClick.AddListener(() => Move(1));

        if (activeIndex < 0)
            SelectFirstUnlocked();
    }

    // Actualiza las flechas por si ganaste una mascota
    void OnEnable()
    {
        collection.OnCreatureUnlocked += HandleCreatureUnlocked;
        RefreshArrows();
    }

    void OnDisable()
    {
        collection.OnCreatureUnlocked -= HandleCreatureUnlocked;
        SaveActiveState();
    }

    void HandleCreatureUnlocked(int index) => RefreshArrows();

    // Las flechas solo aparecen si hay más de una mascota para elegir
    void RefreshArrows()
    {
        bool canSwitch = collection.UnlockedCount > 1;
        previousButton.gameObject.SetActive(canSwitch);
        nextButton.gameObject.SetActive(canSwitch);
    }

    public void SelectIndex(int index)
    {
        if (index >= 0 && index < collection.Count && collection.IsUnlocked(index))
            Select(index);
        else
            SelectFirstUnlocked();
    }

    // Copia los stats de la mascota activa a la colección
    public void SaveActiveState()
    {
        if (activeIndex >= 0)
            collection.SetState(activeIndex, creature.CaptureState());
    }

    void SelectFirstUnlocked()
    {
        for (int i = 0; i < collection.Count; i++)
        {
            if (collection.IsUnlocked(i))
            {
                Select(i);
                return;
            }
        }
    }

    // Avanza o retrocede hasta la próxima mascota desbloqueada
    void Move(int direction)
    {
        if (activeIndex < 0) return;

        int count = collection.Count;
        int next = activeIndex;
        for (int step = 0; step < count; step++)
        {
            next = (next + direction + count) % count;
            if (collection.IsUnlocked(next))
            {
                Select(next);
                return;
            }
        }
    }

    // Guarda la actual y carga la nueva en Creature
    void Select(int index)
    {
        SaveActiveState();
        activeIndex = index;
        creature.SetSpecies(collection.GetSpecies(index), collection.GetState(index));
        nameLabel.text = collection.GetName(index);
        RefreshArrows();
    }
}
