using UnityEngine;
using UnityEngine.UI;
using TMPro;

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
        previousButton.onClick.AddListener(() => Move(-1));
        nextButton.onClick.AddListener(() => Move(1));

        if (activeIndex < 0)
            SelectFirstUnlocked();
    }

    public void SelectIndex(int index)
    {
        if (index >= 0 && index < collection.Count && collection.IsUnlocked(index))
            Select(index);
        else
            SelectFirstUnlocked();
    }

    void OnDisable()
    {
        SaveActiveState();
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

    void Select(int index)
    {
        SaveActiveState();
        activeIndex = index;
        creature.SetSpecies(collection.GetSpecies(index), collection.GetState(index));
        nameLabel.text = collection.GetName(index);
    }

    public void SaveActiveState()
    {
        if (activeIndex >= 0)
            collection.SetState(activeIndex, creature.CaptureState());
    }
}
