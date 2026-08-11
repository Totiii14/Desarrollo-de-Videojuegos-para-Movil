using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MinigameButtonView : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text nameLabel;
    [SerializeField] private Button button;
    [SerializeField] private GameObject lockedOverlay;

    MinigameData boundData;
    Action<MinigameData> onSelectedCallback;

    void Awake()
    {
        // El listener del UnityEvent se suscribe UNA sola vez en el ciclo de vida del componente
        if (button != null)
        {
            button.onClick.AddListener(HandleClick);
        }
    }

    public void Bind(MinigameData data, Action<MinigameData> callback)
    {
        boundData = data;
        onSelectedCallback = callback;

        if (iconImage != null) iconImage.sprite = data.Icon;
        if (nameLabel != null) nameLabel.text = data.DisplayName;

        // NOTA: Conectar con SaveSystem para verificar si está desbloqueado
        bool isUnlocked = data.DefaultUnlockedState;

        if (lockedOverlay != null) lockedOverlay.SetActive(!isUnlocked);
        if (button != null) button.interactable = isUnlocked;
    }

    void HandleClick()
    {
        if (boundData != null && button.interactable)
        {
            onSelectedCallback?.Invoke(boundData);
        }
    }
}