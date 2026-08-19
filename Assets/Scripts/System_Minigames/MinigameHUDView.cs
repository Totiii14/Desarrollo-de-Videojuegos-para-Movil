using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class MinigameHUDView : MonoBehaviour
{
    [Header("Textos Principales")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text coinsText;
    [SerializeField] private TMP_Text timerText;

    [Header("Combo Feedback (Juice)")]
    [SerializeField] private TMP_Text comboText;
    [SerializeField] private CanvasGroup comboGroup;

    [Header("Botones de Control")]
    [SerializeField] private Button quitButton;

    [Header("VFX Prefabs para Pool")]
    [SerializeField] private GameObject comboVFXPrefab;      // Prefab con AutoDespawnVFX
    [SerializeField] private GameObject coinEarnedVFXPrefab;  // Prefab con AutoDespawnVFX

    private int displayedScore;
    private Tween scoreTween;

    public void BindQuitAction(UnityEngine.Events.UnityAction onQuit)
    {
        if (quitButton != null)
        {
            quitButton.onClick.RemoveAllListeners();
            quitButton.onClick.AddListener(onQuit);
        }
    }

    public void ResetHUD()
    {
        displayedScore = 0;
        if (scoreTween != null) scoreTween.Kill();

        if (scoreText != null) scoreText.text = "0";
        if (coinsText != null) coinsText.text = "0";
        if (timerText != null) timerText.text = "00:00";
        if (comboGroup != null) comboGroup.alpha = 0f;
    }

    public void UpdateTimer(float secondsRemaining)
    {
        if (timerText == null) return;

        int seconds = Mathf.Max(0, Mathf.CeilToInt(secondsRemaining));
        timerText.text = $"{seconds / 60:00}:{seconds % 60:00}";
    }

    public void UpdateScore(int targetScore, bool animate = true)
    {
        if (scoreText == null) return;

        if (!animate)
        {
            displayedScore = targetScore;
            scoreText.text = targetScore.ToString();
            return;
        }

        if (scoreTween != null) scoreTween.Kill();
        scoreTween = DOTween.To(() => displayedScore, x =>
        {
            displayedScore = x;
            scoreText.text = displayedScore.ToString();
        }, targetScore, 0.35f).SetEase(Ease.OutQuad);

        scoreText.transform.DOKill();
        scoreText.transform.localScale = Vector3.one;
        scoreText.transform.DOPunchScale(Vector3.one * 0.18f, 0.2f, 1);
    }

    public void UpdateCoins(int totalCoins)
    {
        if (coinsText == null) return;
        coinsText.text = totalCoins.ToString();

        coinsText.transform.DOKill();
        coinsText.transform.localScale = Vector3.one;
        coinsText.transform.DOPunchScale(Vector3.one * 0.25f, 0.2f, 1);

        if (coinEarnedVFXPrefab != null && PoolManager.Instance != null)
        {
            PoolManager.Instance.Spawn(coinEarnedVFXPrefab, coinsText.transform.position, Quaternion.identity);
        }
    }

    public void ShowCombo(int comboCount)
    {
        if (comboText == null || comboGroup == null) return;

        if (comboCount <= 1)
        {
            comboGroup.DOKill();
            comboGroup.DOFade(0f, 0.2f);
            return;
        }

        comboText.text = $"COMBO x{comboCount}!";
        comboGroup.DOKill();
        comboGroup.alpha = 1f;

        comboText.transform.DOKill();
        comboText.transform.localScale = Vector3.one * 0.7f;
        comboText.transform.DOScale(Vector3.one * 1.25f, 0.2f).SetEase(Ease.OutBack).OnComplete(() =>
        {
            comboText.transform.DOScale(Vector3.one, 0.15f);
        });

        if (comboVFXPrefab != null && PoolManager.Instance != null)
        {
            PoolManager.Instance.Spawn(comboVFXPrefab, comboText.transform.position, Quaternion.identity);
        }
    }

    void OnDestroy()
    {
        if (scoreTween != null) scoreTween.Kill();
        if (scoreText != null) scoreText.transform.DOKill();
        if (coinsText != null) coinsText.transform.DOKill();
        if (comboText != null) comboText.transform.DOKill();
        if (comboGroup != null) comboGroup.DOKill();
    }
}