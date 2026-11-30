using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Los botones para cambiar de mascota. Antes de cambiar guarda los stats de la actual
// en la colección y después carga la nueva, salteando las que siguen bloqueadas.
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

    // Conecta los botones y, si el guardado no eligió ninguna, arranca con la primera desbloqueada
    void Start()
    {
        previousButton.onClick.AddListener(() => Move(-1));
        nextButton.onClick.AddListener(() => Move(1));

        if (activeIndex < 0)
            SelectFirstUnlocked();
    }

    // Al volver a la habitación actualiza las flechas, por si ganaste una mascota mientras estabas en otra
    void OnEnable()
    {
        collection.OnCreatureUnlocked += HandleCreatureUnlocked;
        RefreshArrows();
    }

    // Guarda los stats de la mascota actual si este objeto se desactiva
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

    // Elige una mascota por posición (lo usa el guardado al cargar); si no se puede, va a la primera desbloqueada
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

    // Avanza o retrocede (con vuelta al principio) hasta la próxima mascota desbloqueada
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

    // Guarda la actual, carga la nueva en Creature y muestra su nombre
    void Select(int index)
    {
        SaveActiveState();
        activeIndex = index;
        creature.SetSpecies(collection.GetSpecies(index), collection.GetState(index));
        nameLabel.text = collection.GetName(index);
        RefreshArrows();
    }
}
