using UnityEngine;
using TMPro;

public class CollectionUIController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private CreatureCollectionManager collection;

    [Header("Slots (uno por criatura, en orden)")]
    [SerializeField] private TMP_Text[] slotLabels;

    void OnEnable()
    {
        Refresh();
        collection.OnCollectionChanged += Refresh;
    }

    void OnDisable()
    {
        collection.OnCollectionChanged -= Refresh;
    }

    void Refresh()
    {
        int count = Mathf.Min(slotLabels.Length, collection.Count);
        for (int i = 0; i < count; i++)
        {
            if (slotLabels[i] == null) continue;
            slotLabels[i].text = collection.IsUnlocked(i) ? collection.GetName(i) : "???";
        }
    }
}
