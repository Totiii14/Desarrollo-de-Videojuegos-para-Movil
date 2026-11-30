using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Panel de misiones diarias: una fila por misión y el tiempo hasta las próximas
public class DailyQuestUIController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private DailyQuestManager manager;

    [Header("Filas (mismo índice = misma misión). La cantidad la marca claimButtons")]
    [SerializeField] private GameObject[] rowRoots;
    [SerializeField] private TMP_Text[] titleLabels;
    [SerializeField] private TMP_Text[] descriptionLabels;
    [SerializeField] private TMP_Text[] progressLabels;
    [SerializeField] private TMP_Text[] rewardLabels;
    [SerializeField] private Slider[] progressBars;
    [SerializeField] private Button[] claimButtons;
    [SerializeField] private TMP_Text[] claimButtonLabels;

    [Header("Reclamar con anuncio (opcional)")]
    [SerializeField] private Button[] adClaimButtons;

    [Header("Otros")]
    [SerializeField] private TMP_Text resetTimerText;

    float nextTimerUpdate;

    void OnEnable()
    {
        for (int i = 0; i < claimButtons.Length; i++)
        {
            int index = i;
            claimButtons[index].onClick.RemoveAllListeners();
            claimButtons[index].onClick.AddListener(() => manager.TryClaim(index));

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

    void OnDisable() => manager.OnQuestsChanged -= Refresh;

    void Update()
    {
        if (Time.unscaledTime < nextTimerUpdate) return;
        nextTimerUpdate = Time.unscaledTime + 0.5f;
        UpdateTimer();
    }

    void UpdateTimer()
    {
        UIUtils.SetText(resetTimerText, "New quests in " + manager.TimeUntilReset.ToString(@"hh\:mm\:ss"));
    }

    void Refresh()
    {
        var quests = manager.Quests;

        for (int i = 0; i < claimButtons.Length; i++)
        {
            bool hasQuest = i < quests.Count;
            GameObject root = At(rowRoots, i);
            if (root != null) root.SetActive(hasQuest);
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

            claimButtons[i].interactable = quest.CanClaim;
            UIUtils.SetText(At(claimButtonLabels, i), quest.Claimed ? "Claimed" : quest.CanClaim ? "Claim" : "In progress");

            Button adButton = At(adClaimButtons, i);
            if (adButton != null) adButton.gameObject.SetActive(quest.CanClaim && manager.IsAdAvailable);
        }
    }

    // Elemento del arreglo o null si no existe
    static T At<T>(T[] array, int index) where T : class
    {
        return array != null && index < array.Length ? array[index] : null;
    }
}
