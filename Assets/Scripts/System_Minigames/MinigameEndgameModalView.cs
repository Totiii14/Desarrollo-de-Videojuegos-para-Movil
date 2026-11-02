using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public enum EndgameDisplayMode
{
    Defeat,
    Victory
}

[DisallowMultipleComponent]
public class MinigameEndgameModalView : MonoBehaviour
{
    [Header("Estructura de Contenedores")]
    [SerializeField] private CanvasGroup mainCanvasGroup;
    [SerializeField] private RectTransform modalBoxTransform;
    [SerializeField] private GameObject secondChanceRoot;
    [SerializeField] private GameObject finalResultsRoot;

    [Header("Second Chance (Radial & Timer)")]
    [SerializeField] private Image radialCountdownFill;
    [SerializeField] private TMP_Text txtCountdown;
    [SerializeField] private Button btnReviveWithAd;
    [SerializeField] private Button btnSkipRevive;
    [SerializeField] private float countdownDuration = 5f;

    [Header("Visuales de Resultados")]
    [SerializeField] private TMP_Text txtHeaderTitle;
    [SerializeField] private string defeatTitle = "FIN DEL JUEGO";
    [SerializeField] private string victoryTitle = "¡VICTORIA!";
    [SerializeField] private Color defeatHeaderColor = new Color(0.9f, 0.25f, 0.25f);
    [SerializeField] private Color victoryHeaderColor = new Color(0.25f, 0.9f, 0.35f);

    [Header("Métricas")]
    [SerializeField] private TMP_Text txtScore;
    [SerializeField] private TMP_Text txtCoins;
    [SerializeField] private Button btnQuitToBase;
    [SerializeField] private Button btnDoubleCoinsWithAd;

    [Header("Dependencias")]
    [SerializeField] private RewardedAdProvider adProvider;

    public event Action OnReviveConfirmed;
    public event Action<int> OnModalFinalized;

    private Coroutine countdownRoutine;
    private bool hasRevivedThisSession;
    private bool hasDoubledCoins;
    private int currentCoinsEarned;
    private int currentScoreEarned;

    private void Awake()
    {
        if (adProvider == null)
            adProvider = FindAnyObjectByType<RewardedAdProvider>();

        if (btnReviveWithAd != null)
            btnReviveWithAd.onClick.AddListener(HandleReviveClicked);

        if (btnSkipRevive != null)
            btnSkipRevive.onClick.AddListener(TransitionToResults);

        if (btnDoubleCoinsWithAd != null)
            btnDoubleCoinsWithAd.onClick.AddListener(HandleDoubleCoinsClicked);

        if (btnQuitToBase != null)
            btnQuitToBase.onClick.AddListener(HandleQuitClicked);

        gameObject.SetActive(false);
    }

    public void Open(EndgameDisplayMode mode, int score, int coins)
    {
        gameObject.SetActive(true);
        currentScoreEarned = score;
        currentCoinsEarned = coins;
        hasDoubledCoins = false;

        ConfigureVisuals(mode);
        AnimatePanelEntrance();

        bool canAttemptRevive = (mode == EndgameDisplayMode.Defeat)
                                && !hasRevivedThisSession
                                && adProvider != null
                                && adProvider.IsReady;

        if (canAttemptRevive)
        {
            secondChanceRoot.SetActive(true);
            finalResultsRoot.SetActive(false);

            if (countdownRoutine != null) StopCoroutine(countdownRoutine);
            countdownRoutine = StartCoroutine(CountdownRoutine());
        }
        else
        {
            TransitionToResults();
        }
    }

    private void AnimatePanelEntrance()
    {
        if (mainCanvasGroup != null)
        {
            mainCanvasGroup.alpha = 0f;
            mainCanvasGroup.DOFade(1f, 0.25f).SetUpdate(true);
        }

        if (modalBoxTransform != null)
        {
            modalBoxTransform.localScale = Vector3.one * 0.7f;
            modalBoxTransform.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }

    private void ConfigureVisuals(EndgameDisplayMode mode)
    {
        if (txtHeaderTitle != null)
        {
            txtHeaderTitle.text = mode == EndgameDisplayMode.Victory ? victoryTitle : defeatTitle;
            txtHeaderTitle.color = mode == EndgameDisplayMode.Victory ? victoryHeaderColor : defeatHeaderColor;
        }

        if (txtScore != null) txtScore.SetText("{0}", currentScoreEarned);
        if (txtCoins != null) txtCoins.SetText("{0}", currentCoinsEarned);

        if (btnDoubleCoinsWithAd != null)
        {
            bool showDouble = currentCoinsEarned > 0 && adProvider != null && adProvider.IsReady;
            btnDoubleCoinsWithAd.gameObject.SetActive(showDouble);
            btnDoubleCoinsWithAd.interactable = true;
        }
    }

    private IEnumerator CountdownRoutine()
    {
        float timer = countdownDuration;

        while (timer > 0f)
        {
            timer -= Time.unscaledDeltaTime;
            float normalized = Mathf.Clamp01(timer / countdownDuration);

            if (radialCountdownFill != null)
                radialCountdownFill.fillAmount = normalized;

            if (txtCountdown != null)
                txtCountdown.SetText("{0}", Mathf.CeilToInt(timer));

            yield return null;
        }

        TransitionToResults();
    }

    private void HandleReviveClicked()
    {
        if (countdownRoutine != null)
        {
            StopCoroutine(countdownRoutine);
            countdownRoutine = null;
        }

        btnReviveWithAd.interactable = false;

        adProvider.Show(success =>
        {
            btnReviveWithAd.interactable = true;

            if (success)
            {
                hasRevivedThisSession = true;
                AnimatePanelExit(() =>
                {
                    gameObject.SetActive(false);
                    OnReviveConfirmed?.Invoke();
                });
            }
            else
            {
                TransitionToResults();
            }
        });
    }

    private void HandleDoubleCoinsClicked()
    {
        if (hasDoubledCoins || adProvider == null || !adProvider.IsReady) return;

        btnDoubleCoinsWithAd.interactable = false;

        adProvider.Show(success =>
        {
            if (success)
            {
                hasDoubledCoins = true;
                currentCoinsEarned *= 2;
                if (txtCoins != null) txtCoins.SetText("{0}", currentCoinsEarned);
                btnDoubleCoinsWithAd.gameObject.SetActive(false);
            }
            else
            {
                btnDoubleCoinsWithAd.interactable = true;
            }
        });
    }

    private void TransitionToResults()
    {
        if (countdownRoutine != null)
        {
            StopCoroutine(countdownRoutine);
            countdownRoutine = null;
        }

        if (secondChanceRoot != null) secondChanceRoot.SetActive(false);

        if (finalResultsRoot != null)
        {
            finalResultsRoot.SetActive(true);
            finalResultsRoot.transform.localScale = Vector3.one * 0.9f;
            finalResultsRoot.transform.DOScale(1f, 0.2f).SetEase(Ease.OutQuad).SetUpdate(true);
        }
    }

    private void HandleQuitClicked()
    {
        // 1. Desactivar botón para evitar multi-clic
        if (btnQuitToBase != null)
            btnQuitToBase.interactable = false;

        // 2. Detener cualquier corrutina de cuenta regresiva
        if (countdownRoutine != null)
        {
            StopCoroutine(countdownRoutine);
            countdownRoutine = null;
        }

        // 3. Matar tweens activos en el modal
        if (mainCanvasGroup != null) mainCanvasGroup.DOKill();
        if (modalBoxTransform != null) modalBoxTransform.DOKill();

        // 4. Guardar datos locales
        int coinsToDeliver = currentCoinsEarned;

        // 5. Apagar visual inmediatamente para feedback instantáneo
        gameObject.SetActive(false);

        // 6. DISPARAR EVENTO DE FORMA SÍNCRONA (Garantía absoluta de salida)
        Debug.Log($"[MinigameEndgameModalView] Salida confirmada por el usuario. Entregando {coinsToDeliver} monedas.");
        OnModalFinalized?.Invoke(coinsToDeliver);
    }



    private void AnimatePanelExit(Action onComplete)
    {
        bool hasCanvasGroup = mainCanvasGroup != null;
        bool hasBox = modalBoxTransform != null;

        // Si faltan referencias en el Inspector, salir instantáneamente sin colgar la ejecución
        if (!hasCanvasGroup && !hasBox)
        {
            onComplete?.Invoke();
            return;
        }

        Sequence exitSeq = DOTween.Sequence().SetUpdate(true);

        if (hasCanvasGroup)
        {
            mainCanvasGroup.DOKill();
            exitSeq.Join(mainCanvasGroup.DOFade(0f, 0.15f));
        }

        if (hasBox)
        {
            modalBoxTransform.DOKill();
            exitSeq.Join(modalBoxTransform.DOScale(0.8f, 0.15f).SetEase(Ease.InQuad));
        }

        exitSeq.OnComplete(() => onComplete?.Invoke());
    }






    public void ResetState()
    {
        hasRevivedThisSession = false;
        hasDoubledCoins = false;
        if (countdownRoutine != null)
        {
            StopCoroutine(countdownRoutine);
            countdownRoutine = null;
        }
        gameObject.SetActive(false);
    }
}