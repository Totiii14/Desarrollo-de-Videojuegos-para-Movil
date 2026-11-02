using UnityEngine;
using UnityEngine.UI;
using TMPro;

[DisallowMultipleComponent]
public class AdsDebugTesting : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private RewardedAdProvider adProvider;
    [SerializeField] private DailyQuestManager dailyQuestManager;

    [Header("UI Controles")]
    [SerializeField] private Button btnShowAd;
    [SerializeField] private Button btnReloadAd;
    [SerializeField] private Button btnSimulateQuestAd;
    [SerializeField] private TMP_Text txtStatus;

    private void Awake()
    {
        if (adProvider == null)
            adProvider = Object.FindAnyObjectByType<RewardedAdProvider>();

        if (dailyQuestManager == null)
            dailyQuestManager = Object.FindAnyObjectByType<DailyQuestManager>();
    }

    private void Start()
    {
        if (btnShowAd != null)
            btnShowAd.onClick.AddListener(OnShowAdClicked);

        if (btnReloadAd != null)
            btnReloadAd.onClick.AddListener(OnReloadAdClicked);

        if (btnSimulateQuestAd != null)
            btnSimulateQuestAd.onClick.AddListener(OnSimulateQuestAdClicked);
    }

    private void Update()
    {
        if (txtStatus == null || adProvider == null) return;

        bool ready = adProvider.IsReady;
        txtStatus.SetText(ready ? "Estado Ad: <color=green>LISTO</color>" : "Estado Ad: <color=red>CARGANDO / NO DISPONIBLE</color>");

        if (btnShowAd != null)
            btnShowAd.interactable = ready;
    }

    private void OnShowAdClicked()
    {
        Debug.Log("[AdsHarness] Solicitando visualización de anuncio de prueba...");

        adProvider.Show(success =>
        {
            Debug.Log(success
                ? "<color=green>[AdsHarness] Prueba EXITOSA: Usuario completó el anuncio.</color>"
                : "<color=orange>[AdsHarness] Prueba CANCELADA o FALLIDA: No se completó el anuncio.</color>");
        });
    }

    private void OnReloadAdClicked()
    {
        if (adProvider is GoogleRewardedAdProvider googleProvider)
        {
            Debug.Log("[AdsHarness] Forzando recarga de anuncio...");
            googleProvider.LoadRewardedAd();
        }
    }

    private void OnSimulateQuestAdClicked()
    {
        if (dailyQuestManager == null)
        {
            Debug.LogWarning("[AdsHarness] No hay DailyQuestManager en escena.");
            return;
        }

        Debug.Log("[AdsHarness] Ejecutando ClaimWithAd(0) en DailyQuestManager...");
        dailyQuestManager.ClaimWithAd(0);
    }
}