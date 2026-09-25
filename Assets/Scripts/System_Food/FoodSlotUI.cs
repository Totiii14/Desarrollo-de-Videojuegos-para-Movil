using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(UIDragToWorldDispatcher))]
public class FoodSlotUI : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text countLabel; // Ahora es TextMeshProUGUI (Canvas)

    public FoodType CurrentFood { get; private set; }
    public UIDragToWorldDispatcher DragDispatcher { get; private set; }

    public bool HasStock => _currentStock > 0;
    private int _currentStock;

    private void Awake()
    {
        DragDispatcher = GetComponent<UIDragToWorldDispatcher>();
    }

    public void Bind(FoodType food, int stock)
    {
        CurrentFood = food;
        _currentStock = stock;

        if (iconImage != null && food != null)
            iconImage.sprite = food.icon;

        RefreshStock(stock);
    }

    public void RefreshStock(int count)
    {
        _currentStock = count;
        if (countLabel != null)
            countLabel.SetText("{0}", count); // Zero-Allocation nativo de TMP

        if (iconImage != null)
            iconImage.color = HasStock ? Color.white : new Color(1f, 1f, 1f, 0.35f);
    }
}