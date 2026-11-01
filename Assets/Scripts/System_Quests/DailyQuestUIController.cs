using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DailyQuestUIController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private DailyQuestManager manager;

    [Header("Filas (mismo indice = misma mision del dia). La cantidad de filas la marca claimButtons.")]
    [SerializeField] private GameObject[] rowRoots;
    [SerializeField] private TMP_Text[] titleLabels;
    [SerializeField] private TMP_Text[] descriptionLabels;
    [SerializeField] private TMP_Text[] progressLabels;
    [SerializeField] private TMP_Text[] rewardLabels;
    [SerializeField] private Slider[] progressBars;
    [SerializeField] private Image[] iconImages;
    [SerializeField] private Button[] claimButtons;
    [SerializeField] private TMP_Text[] claimButtonLabels;

    [Header("Reclamar con anuncio")]
    [SerializeField] private Button[] adClaimButtons;

    [Header("Otros")]
    [SerializeField] private TMP_Text resetTimerText;

    float nextTimerUpdate;

    void OnEnable()
    {
        int rows = claimButtons.Length;
        for (int i = 0; i < rows; i++)
        {
            int index = i;

            if (claimButtons[index] != null)
            {
                claimButtons[index].onClick.RemoveAllListeners();
                claimButtons[index].onClick.AddListener(() => manager.TryClaim(index));
            }

            Button adButton = At(adClaimButtons, index);
            if (adButton != null)
            {
                adButton.onClick.RemoveAllListeners();
                adButton.onClick.AddListener(() => manager.ClaimWithAd(index));
            }
        }

        Refresh();
        UpdateTimer();
        manager.OnQuestsChanged += Refresh;
    }

    void OnDisable()
    {
        manager.OnQuestsChanged -= Refresh;
    }

    void Update()
    {
        if (Time.unscaledTime < nextTimerUpdate) return;
        nextTimerUpdate = Time.unscaledTime + 0.5f;
        UpdateTimer();
    }

    void UpdateTimer()
    {
        if (resetTimerText == null) return;
        resetTimerText.text = "Nuevas misiones en " + manager.TimeUntilReset.ToString(@"hh\:mm\:ss");
    }

    void Refresh()
    {
        var quests = manager.Quests;

        for (int i = 0; i < claimButtons.Length; i++)
        {
            bool hasQuest = i < quests.Count;

            GameObject root = At(rowRoots, i);
            if (root != null) 
                root.SetActive(hasQuest);
            if (!hasQuest) continue;

            DailyQuestManager.ActiveQuest quest = quests[i];
            QuestDefinition def = quest.Definition;

            UIUtils.SetText(At(titleLabels, i), def.Title);
            UIUtils.SetText(At(descriptionLabels, i), def.Description);
            UIUtils.SetText(At(progressLabels, i), $"{quest.Progress}/{def.TargetAmount}");
            UIUtils.SetText(At(rewardLabels, i), def.DescribeRewards());

            Slider bar = At(progressBars, i);
            if (bar != null)
            {
                bar.minValue = 0f;
                bar.maxValue = 1f;
                bar.value = quest.Fraction;
            }

            Image icon = At(iconImages, i);
            if (icon != null)
            {
                icon.sprite = def.Icon;
                icon.enabled = def.Icon != null;
            }

            bool canClaim = quest.IsCompleted && !quest.Claimed;
            if (claimButtons[i] != null) 
                claimButtons[i].interactable = canClaim;
            UIUtils.SetText(At(claimButtonLabels, i), quest.Claimed ? "Reclamado" : canClaim ? "Reclamar" : "En curso");

            Button adButton = At(adClaimButtons, i);
            if (adButton != null)
                adButton.gameObject.SetActive(canClaim && manager.IsAdAvailable);
        }
    }

    static T At<T>(T[] array, int index) where T : class
    {
        return array != null && index < array.Length ? array[index] : null;
    }
}
