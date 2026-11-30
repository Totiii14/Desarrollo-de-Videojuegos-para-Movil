using System;
using UnityEngine;
using GoogleMobileAds.Api;

// Anuncios con recompensa de AdMob (IDs de prueba de Google). Deja siempre uno precargado.
[DisallowMultipleComponent]
public class GoogleRewardedAdProvider : RewardedAdProvider
{
    private const string AndroidTestAdUnitId = "ca-app-pub-3940256099942544/5224354917";
    private const string IosTestAdUnitId = "ca-app-pub-3940256099942544/1712485313";

    private RewardedAd rewardedAd;
    private Action<bool> currentCallback;
    private bool isInitialized;
    private bool isLoading;

    public override bool IsReady => isInitialized && rewardedAd != null && rewardedAd.CanShowAd();

    private void Awake()
    {
        MobileAds.Initialize(_ =>
        {
            isInitialized = true;
            LoadRewardedAd();
        });
    }

    private void OnDestroy() => DestroyCurrentAd();

    public void LoadRewardedAd()
    {
        if (isLoading || (rewardedAd != null && rewardedAd.CanShowAd())) return;

        DestroyCurrentAd();
        isLoading = true;

        RewardedAd.Load(AdUnitId, new AdRequest(), (ad, error) =>
        {
            isLoading = false;
            if (error != null || ad == null)
            {
                Debug.LogError($"[AdMob] Error al cargar anuncio: {error?.GetMessage()}");
                return;
            }

            rewardedAd = ad;
            rewardedAd.OnAdFullScreenContentClosed += () => FinishAndReload(false);
            rewardedAd.OnAdFullScreenContentFailed += failure =>
            {
                Debug.LogError($"[AdMob] Error al mostrar anuncio: {failure.GetMessage()}");
                FinishAndReload(false);
            };
        });
    }

    protected override void ShowInternal(Action<bool> onFinished)
    {
        if (!IsReady)
        {
            onFinished?.Invoke(false);
            LoadRewardedAd();
            return;
        }

        currentCallback = onFinished;
        rewardedAd.Show(_ => Finish(true));
    }

    // Avisa el resultado una sola vez (la recompensa llega antes que el cierre)
    private void Finish(bool success)
    {
        currentCallback?.Invoke(success);
        currentCallback = null;
    }

    private void FinishAndReload(bool success)
    {
        Finish(success);
        LoadRewardedAd();
    }

    private void DestroyCurrentAd()
    {
        if (rewardedAd == null) return;
        rewardedAd.Destroy();
        rewardedAd = null;
    }

    private static string AdUnitId =>
#if UNITY_IPHONE || UNITY_IOS
        IosTestAdUnitId;
#else
        AndroidTestAdUnitId;
#endif
}
