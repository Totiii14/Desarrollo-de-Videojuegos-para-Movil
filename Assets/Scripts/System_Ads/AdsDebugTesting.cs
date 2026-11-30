using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Panel de prueba de anuncios (objeto Debug_Ads, desactivado en la escena)
[DisallowMultipleComponent]
public class AdsDebugTesting : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GoogleRewardedAdProvider adProvider;
    [SerializeField] private DailyQuestManager dailyQuestManager;

    [Header("UI")]
    [SerializeField] private Button btnShowAd;
    [SerializeField] private Button btnReloadAd;
    [SerializeField] private Button btnSimulateQuestAd;
    [SerializeField] private TMP_Text txtStatus;

    private void Start()
    {
        btnShowAd.onClick.AddListener(ShowAd);
        btnReloadAd.onClick.AddListener(adProvider.LoadRewardedAd);
        btnSimulateQuestAd.onClick.AddListener(() => dailyQuestManager.ClaimWithAd(0));
    }

    private void Update()
    {
        bool ready = adProvider.IsReady;
        txtStatus.SetText(ready ? "Ad status: <color=green>READY</color>" : "Ad status: <color=red>LOADING</color>");
        btnShowAd.interactable = ready;
    }

    private void ShowAd()
    {
        adProvider.Show(success => Debug.Log(success ? "[AdsDebug] Anuncio completado" : "[AdsDebug] Anuncio cancelado o fallido"));
    }
}
