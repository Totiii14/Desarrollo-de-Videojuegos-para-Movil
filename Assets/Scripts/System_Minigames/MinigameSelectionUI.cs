using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

[RequireComponent(typeof(CanvasGroup))]
public class MinigameSelectionUI : MonoBehaviour
{
    [Header("Datos")]
    [SerializeField] private MinigameData[] availableMinigames;

    [Header("UI")]
    [SerializeField] private Transform buttonContainer;
    [SerializeField] private MinigameButtonView buttonPrefab;
    [SerializeField] private CanvasGroup canvasGroup;

    [Header("Sistema")]
    [SerializeField] private MinigameManager minigameManager;

    readonly List<MinigameButtonView> pooledViews = new List<MinigameButtonView>(8);

    void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
    }

    void OnEnable()
    {
        AnimateWindowOpen();
        BuildButtons();
    }

    void AnimateWindowOpen()
    {
        if (canvasGroup != null)
        {
            canvasGroup.DOKill();
            canvasGroup.alpha = 0f;
            transform.localScale = Vector3.one * 0.9f;

            canvasGroup.DOFade(1f, 0.25f);
            transform.DOScale(Vector3.one, 0.25f).SetEase(Ease.OutBack);
        }
    }

    void BuildButtons()
    {
        int requiredCount = availableMinigames != null ? availableMinigames.Length : 0;

        while (pooledViews.Count < requiredCount)
        {
            MinigameButtonView newView = Instantiate(buttonPrefab, buttonContainer);
            pooledViews.Add(newView);
        }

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

    void OnDisable()
    {
        if (canvasGroup != null) canvasGroup.DOKill();
        transform.DOKill(); // Blindaje contra leaks
    }
}