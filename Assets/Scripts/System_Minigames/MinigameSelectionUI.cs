using System.Collections.Generic;
using UnityEngine;

public class MinigameSelectionUI : MonoBehaviour
{
    [Header("Datos")]
    [SerializeField] private MinigameData[] availableMinigames;

    [Header("UI")]
    [SerializeField] private Transform buttonContainer;
    [SerializeField] private MinigameButtonView buttonPrefab;

    [Header("Sistema")]
    [SerializeField] private MinigameManager minigameManager;

    readonly List<MinigameButtonView> pooledViews = new List<MinigameButtonView>(8);

    void OnEnable()
    {
        BuildButtons();
    }

    void BuildButtons()
    {
        int requiredCount = availableMinigames != null ? availableMinigames.Length : 0;

        // Instanciar únicamente si el pool de vistas es insuficiente
        while (pooledViews.Count < requiredCount)
        {
            MinigameButtonView newView = Instantiate(buttonPrefab, buttonContainer);
            pooledViews.Add(newView);
        }

        // Asignar datos y actualizar visibilidad sin Destroy
        for (int i = 0; i < pooledViews.Count; i++)
        {
            if (i < requiredCount && availableMinigames[i] != null)
            {
                pooledViews[i].gameObject.SetActive(true);
                pooledViews[i].Bind(availableMinigames[i], OnMinigameSelected);
            }
            else
            {
                pooledViews[i].gameObject.SetActive(false);
            }
        }
    }

    void OnMinigameSelected(MinigameData data)
    {
        minigameManager.LaunchMinigame(data);
    }
}