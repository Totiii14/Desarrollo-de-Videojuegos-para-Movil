using System;
using UnityEngine;
using GoogleMobileAds.Api;

[DisallowMultipleComponent]
public class GoogleRewardedAdProvider : RewardedAdProvider
{
    [Header("Ad Unit IDs Oficiales de Prueba (Google)")]
    private const string AndroidTestAdUnitId = "ca-app-pub-3940256099942544/5224354917";
    private const string IosTestAdUnitId = "ca-app-pub-3940256099942544/1712485313";

    private RewardedAd _rewardedAd;
    private Action<bool> _currentCallback;
    private bool _isInitialized;
    private bool _isLoading;

    public override bool IsReady => _isInitialized && _rewardedAd != null && _rewardedAd.CanShowAd();

    private void Awake()
    {
        InitializeMobileAds();
    }

    private void InitializeMobileAds()
    {
        MobileAds.Initialize(initStatus =>
        {
            _isInitialized = true;
            Debug.Log("[AdMob] SDK inicializado correctamente.");
            LoadRewardedAd();
        });
    }

    public void LoadRewardedAd()
    {
        if (_isLoading) return;
        if (_rewardedAd != null && _rewardedAd.CanShowAd()) return;

        // Liberación de memoria nativa antes de pedir una nueva instancia
        DestroyCurrentAd();

        string adUnitId = GetAdUnitId();
        var adRequest = new AdRequest();
        _isLoading = true;

        Debug.Log($"[AdMob] Solicitando carga de Rewarded Ad ({adUnitId})...");

        RewardedAd.Load(adUnitId, adRequest, (ad, error) =>
        {
            _isLoading = false;

            if (error != null || ad == null)
            {
                Debug.LogError($"[AdMob] Error al cargar anuncio: {error?.GetMessage()}");
                return;
            }

            _rewardedAd = ad;
            RegisterAdEvents(_rewardedAd);
            Debug.Log("[AdMob] Rewarded Ad cargado y listo para mostrar.");
        });
    }

    protected override void ShowInternal(Action<bool> onFinished)
    {
        if (!IsReady)
        {
            Debug.LogWarning("[AdMob] Se intentó mostrar el anuncio, pero no está listo.");
            onFinished?.Invoke(false);
            LoadRewardedAd();
            return;
        }

        _currentCallback = onFinished;

        _rewardedAd.Show(reward =>
        {
            Debug.Log($"[AdMob] Recompensa otorgada al usuario: {reward.Type} x {reward.Amount}");
            _currentCallback?.Invoke(true);
            _currentCallback = null;
        });
    }

    private void RegisterAdEvents(RewardedAd ad)
    {
        ad.OnAdFullScreenContentClosed += () =>
        {
            Debug.Log("[AdMob] Anuncio cerrado por el usuario.");
            if (_currentCallback != null)
            {
                _currentCallback.Invoke(false);
                _currentCallback = null;
            }
            LoadRewardedAd(); // Pre-cache automático para el próximo intento
        };

        ad.OnAdFullScreenContentFailed += (error) =>
        {
            Debug.LogError($"[AdMob] Fallo al presentar pantalla completa: {error.GetMessage()}");
            if (_currentCallback != null)
            {
                _currentCallback.Invoke(false);
                _currentCallback = null;
            }
            LoadRewardedAd();
        };
    }

    private void DestroyCurrentAd()
    {
        if (_rewardedAd != null)
        {
            _rewardedAd.Destroy();
            _rewardedAd = null;
        }
    }

    private string GetAdUnitId()
    {
#if UNITY_ANDROID
        return AndroidTestAdUnitId;
#elif UNITY_IPHONE || UNITY_IOS
        return IosTestAdUnitId;
#else
        return AndroidTestAdUnitId; // Fallback para pruebas en Editor
#endif
    }

    private void OnDestroy()
    {
        DestroyCurrentAd();
    }
}