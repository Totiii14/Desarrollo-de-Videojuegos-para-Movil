using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Vista de una fila de la tienda de cosméticos (prefab CosmeticRow).
// No tiene lógica: CosmeticShopUIController la instancia, le pasa el item y le dice qué mostrar.
public class CosmeticShopRow : MonoBehaviour
{
    [Header("Referencias del prefab")]
    [SerializeField] private TMP_Text nameLabel;
    [SerializeField] private TMP_Text priceLabel;
    [SerializeField] private TMP_Text ownedLabel;
    [SerializeField] private Button actionButton;
    [SerializeField] private TMP_Text actionButtonLabel;
    [Tooltip("Opcional: muestra el Shop Icon del item.")]
    [SerializeField] private Image icon;

    public CosmeticItem Item { get; private set; }

    public void Bind(CosmeticItem item, Action<CosmeticShopRow> onActionPressed)
    {
        Item = item;
        gameObject.name = "CosmeticRow_" + (item != null ? item.ItemID : "null");

        UIUtils.SetText(nameLabel, item != null ? item.DisplayName : "");

        if (icon != null)
        {
            icon.sprite = item != null ? item.ShopIcon : null;
            icon.enabled = icon.sprite != null;
        }

        if (actionButton != null)
        {
            actionButton.onClick.RemoveAllListeners();
            actionButton.onClick.AddListener(() => onActionPressed?.Invoke(this));
        }
    }

    public void SetState(string buttonText, bool interactable, string price, string owned)
    {
        UIUtils.SetText(actionButtonLabel, buttonText);
        UIUtils.SetText(priceLabel, price);
        UIUtils.SetText(ownedLabel, owned);
        if (actionButton != null) actionButton.interactable = interactable;
    }
}
