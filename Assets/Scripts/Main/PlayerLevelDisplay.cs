using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class PlayerLevelDisplay : MonoBehaviour
{
    [SerializeField] private PlayerProgressionManager progression;
    [SerializeField] private TMP_Text levelLabel;
    [SerializeField] private Slider xpSlider;
    [SerializeField] private float sliderAnimationDuration = 0.3f;

    void OnEnable()
    {
        if (progression == null) progression = PlayerProgressionManager.Instance;
        if (progression == null) return;

        progression.OnProgressChanged += Refresh;
        progression.OnLevelUp += HandleLevelUp;
        Refresh();
    }

    void OnDisable()
    {
        if (progression != null)
        {
            progression.OnProgressChanged -= Refresh;
            progression.OnLevelUp -= HandleLevelUp;
        }

        if (xpSlider != null) xpSlider.DOKill();
        if (levelLabel != null) levelLabel.transform.DOKill();
    }

    void Refresh()
    {
        UIUtils.SetText(levelLabel, "Jugador Nv. " + progression.Level);

        if (xpSlider == null) return;
        float target = progression.XpToNextLevel > 0 ? (float)progression.Xp / progression.XpToNextLevel : 0f;
        xpSlider.DOKill();
        xpSlider.DOValue(target, sliderAnimationDuration).SetEase(Ease.OutQuad);
    }

    void HandleLevelUp(int newLevel)
    {
        if (levelLabel == null) return;

        levelLabel.transform.DOKill();
        levelLabel.transform.localScale = Vector3.one;
        levelLabel.transform.DOPunchScale(Vector3.one * 0.4f, 0.4f, 1);
    }
}
