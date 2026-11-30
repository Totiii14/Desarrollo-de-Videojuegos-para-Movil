using TMPro;
using DG.Tweening;

public static class UIUtils
{
    public static void SetText(TMP_Text label, string value)
    {
        if (label != null) label.text = value;
    }

    // Muestra un mensaje y lo borra después de unos segundos
    public static void ShowTemporary(TMP_Text label, string message, float duration)
    {
        if (label == null) return;

        DOTween.Kill(label);
        label.text = message;
        if (!string.IsNullOrEmpty(message))
            DOVirtual.DelayedCall(duration, () => label.text = "").SetTarget(label);
    }
}
