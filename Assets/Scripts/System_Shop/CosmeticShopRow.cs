using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Una fila de la tienda de cosméticos; solo muestra lo que le dice CosmeticShopUIController
public class CosmeticShopRow : MonoBehaviour
{
    [Header("Referencias del prefab")]
    [SerializeField] private TMP_Text nameLabel;
    [SerializeField] private TMP_Text priceLabel;
    [SerializeField] private TMP_Text ownedLabel;
    [SerializeField] private Button actionButton;
    [SerializeField] private TMP_Text actionButtonLabel;
    [SerializeField] private Image icon;

    public CosmeticItem Item { get; private set; }

    public void Bind(CosmeticItem item, Action<CosmeticShopRow> onActionPressed)
    {
        Item = item;
        gameObject.name = "CosmeticRow_" + item.ItemID;
        UIUtils.SetText(nameLabel, item.DisplayName);

        if (icon != null)
        {
            icon.sprite = item.ShopIcon;
            icon.enabled = icon.sprite != null;
        }

        actionButton.onClick.RemoveAllListeners();
        actionButton.onClick.AddListener(() => onActionPressed(this));
    }

    public void SetState(string buttonText, bool interactable, string price, string owned)
    {
        UIUtils.SetText(actionButtonLabel, buttonText);
        UIUtils.SetText(priceLabel, price);
        UIUtils.SetText(ownedLabel, owned);
        actionButton.interactable = interactable;
    }
}
