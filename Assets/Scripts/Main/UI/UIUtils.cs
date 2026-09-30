using TMPro;

public static class UIUtils
{
    public static void SetText(TMP_Text label, string value)
    {
        if (label != null)
            label.text = value;
    }
}
