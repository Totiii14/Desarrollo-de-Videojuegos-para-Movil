using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

// Muestra el nivel del jugador y su barra de XP. La barra se llena animada
// y el número hace un pequeño "salto" al subir de nivel.
public class PlayerLevelDisplay : MonoBehaviour
{
    [SerializeField] private PlayerProgressionManager progression;
    [SerializeField] private TMP_Text levelLabel;
    [SerializeField] private Slider xpSlider;
    [SerializeField] private float sliderAnimationDuration = 0.3f;

    // Si no tiene la progresión asignada (por ejemplo, desde el prefab) la busca sola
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

    // Actualiza el texto del nivel y anima la barra hasta la XP actual
    void Refresh()
    {
        UIUtils.SetText(levelLabel, "Lv. " + progression.Level);

        if (xpSlider == null) return;
        float target = progression.XpToNextLevel > 0 ? (float)progression.Xp / progression.XpToNextLevel : 0f;
        xpSlider.DOKill();
        xpSlider.DOValue(target, sliderAnimationDuration).SetEase(Ease.OutQuad);
    }

    // El "salto" del número al subir de nivel
    void HandleLevelUp(int newLevel)
    {
        if (levelLabel == null) return;

        levelLabel.transform.DOKill();
        levelLabel.transform.localScale = Vector3.one;
        levelLabel.transform.DOPunchScale(Vector3.one * 0.4f, 0.4f, 1);
    }
}
