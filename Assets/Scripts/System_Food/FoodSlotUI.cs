using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Un slot de la lista de comida: el ícono y cuántas unidades quedan.
// Si no queda ninguna, el ícono se ve transparente y no se puede arrastrar.
[RequireComponent(typeof(UIDragToWorldDispatcher))]
public class FoodSlotUI : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text countLabel;

    private int currentStock;

    public FoodType CurrentFood { get; private set; }
    public UIDragToWorldDispatcher DragDispatcher { get; private set; }
    public bool HasStock => currentStock > 0;

    private void Awake()
    {
        DragDispatcher = GetComponent<UIDragToWorldDispatcher>();
    }

    // Le asigna la comida que representa y su cantidad inicial
    public void Bind(FoodType food, int stock)
    {
        CurrentFood = food;
        if (iconImage != null) iconImage.sprite = food.icon;
        RefreshStock(stock);
    }

    // Actualiza el número y oscurece el ícono si no queda nada
    public void RefreshStock(int count)
    {
        currentStock = count;
        if (countLabel != null) countLabel.SetText("{0}", count);
        if (iconImage != null) iconImage.color = HasStock ? Color.white : new Color(1f, 1f, 1f, 0.35f);
    }
}
