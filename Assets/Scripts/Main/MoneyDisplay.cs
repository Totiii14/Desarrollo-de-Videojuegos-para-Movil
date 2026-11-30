using UnityEngine;
using TMPro;

// Muestra la plata del jugador y se actualiza sola cuando cambia
public class MoneyDisplay : MonoBehaviour
{
    [SerializeField] private EconomyManager economy;
    [SerializeField] private TMP_Text label;

    void OnEnable()
    {
        Refresh();
        economy.OnMoneyChanged += Refresh;
    }

    void OnDisable()
    {
        economy.OnMoneyChanged -= Refresh;
    }

    void Refresh() => label.text = economy.Money.ToString();
}
