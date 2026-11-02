using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

[DisallowMultipleComponent]
public class MinigameGameOverView : MonoBehaviour
{
    [Header("Paneles de Estado")]
    [SerializeField] private GameObject secondChanceRoot;
    [SerializeField] private GameObject finalResultsRoot;

    [Header("Second Chance (Revivir)")]
    [SerializeField] private Button btnReviveWithAd;
    [SerializeField] private Button btnSkipRevive;
    [SerializeField] private TMP_Text txtCountdown;
    [SerializeField] private float countdownDuration = 5f;

    [Header("Final Results")]
    [SerializeField] private TMP_Text txtScore;
    [SerializeField] private TMP_Text txtCoins;
    [SerializeField] private Button btnQuitToBase;

    [Header("Dependencias")]
    [SerializeField] private RewardedAdProvider adProvider;

    public event Action OnReviveConfirmed;
    public event Action OnGameOverFinalized;

    private Coroutine _countdownRoutine;
    private bool _hasRevivedThisSession;

    private void Awake()
    {
        if (adProvider == null)
            adProvider = UnityEngine.Object.FindAnyObjectByType<RewardedAdProvider>();

        if (btnReviveWithAd != null)
            btnReviveWithAd.onClick.AddListener(HandleReviveClicked);

        if (btnSkipRevive != null)
            btnSkipRevive.onClick.AddListener(ShowFinalResults);

        if (btnQuitToBase != null)
            btnQuitToBase.onClick.AddListener(() => OnGameOverFinalized?.Invoke());

        gameObject.SetActive(false);
    }

    public void Open(int currentScore, int currentCoins)
    {
        gameObject.SetActive(true);

        if (txtScore != null) txtScore.SetText("{0}", currentScore);
        if (txtCoins != null) txtCoins.SetText("{0}", currentCoins);

        bool canRevive = !_hasRevivedThisSession && adProvider != null && adProvider.IsReady;

        if (canRevive)
        {
            secondChanceRoot.SetActive(true);
            finalResultsRoot.SetActive(false);

            if (_countdownRoutine != null) StopCoroutine(_countdownRoutine);
            _countdownRoutine = StartCoroutine(CountdownRoutine());
        }
        else
        {
            ShowFinalResults();
        }
    }

    private IEnumerator CountdownRoutine()
    {
        float timer = countdownDuration;
        while (timer > 0f)
        {
            timer -= Time.unscaledDeltaTime;
            if (txtCountdown != null)
                txtCountdown.SetText("{0}", Mathf.CeilToInt(timer));
            yield return null;
        }

        ShowFinalResults();
    }

    private void HandleReviveClicked()
    {
        if (_countdownRoutine != null)
        {
            StopCoroutine(_countdownRoutine);
            _countdownRoutine = null;
        }

        btnReviveWithAd.interactable = false;

        adProvider.Show(success =>
        {
            btnReviveWithAd.interactable = true;

            if (success)
            {
                _hasRevivedThisSession = true;
                gameObject.SetActive(false);
                OnReviveConfirmed?.Invoke();
            }
            else
            {
                ShowFinalResults();
            }
        });
    }

    public void ShowFinalResults()
    {
        if (_countdownRoutine != null)
        {
            StopCoroutine(_countdownRoutine);
            _countdownRoutine = null;
        }

        secondChanceRoot.SetActive(false);
        finalResultsRoot.SetActive(true);
    }

    public void ResetState()
    {
        _hasRevivedThisSession = false;
        if (_countdownRoutine != null)
        {
            StopCoroutine(_countdownRoutine);
            _countdownRoutine = null;
        }
        gameObject.SetActive(false);
    }
}