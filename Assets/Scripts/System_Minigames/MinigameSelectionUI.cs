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

    [Header("Energía")]
    [SerializeField] private Creature creature;
    [Tooltip("Energía mínima para jugar; conviene que sea igual al costo del MinigameRewardsBridge")]
    [SerializeField] private float minEnergyToPlay = 15f;
    [SerializeField] private float warningHoldSeconds = 1.8f;
    [SerializeField] private float warningFadeSeconds = 0.6f;

    const string NoEnergyMessage = "Not enough energy! Let your pet sleep first.";

    readonly List<MinigameButtonView> pooledViews = new List<MinigameButtonView>(8);
    UIPanel panel;

    bool HasEnoughEnergy => creature == null || creature.energy >= minEnergyToPlay;

    void Awake()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        panel = GetComponent<UIPanel>();
        if (creature == null) creature = FindAnyObjectByType<Creature>();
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

    // Sin energía no arranca: cierra el panel y muestra el aviso
    void OnMinigameSelected(MinigameData data)
    {
        if (!HasEnoughEnergy)
        {
            if (panel != null) panel.Close();
            ScreenToast.Show(NoEnergyMessage, warningHoldSeconds, warningFadeSeconds);
            return;
        }

        minigameManager.LaunchMinigame(data);
    }

    void OnDisable()
    {
        if (canvasGroup != null) canvasGroup.DOKill();
        transform.DOKill();
    }
}