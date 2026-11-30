using System.Collections.Generic;
using UnityEngine;

// Cuenta los paneles abiertos y bloquea el carrusel
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    public static bool IsUIBlocking => Instance != null && Instance.openPanelsCount > 0;

    private int openPanelsCount;
    private readonly List<UIPanel> allPanels = new List<UIPanel>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    // Cada UIPanel se registra solo al arrancar
    public void RegisterPanel(UIPanel panel)
    {
        if (allPanels.Contains(panel)) return;

        allPanels.Add(panel);
        panel.OnPanelStateChanged += HandlePanelStateChanged;
        if (panel.IsOpen) openPanelsCount++;
    }

    public void UnregisterPanel(UIPanel panel)
    {
        if (allPanels.Remove(panel))
            panel.OnPanelStateChanged -= HandlePanelStateChanged;
    }

    private void HandlePanelStateChanged(UIPanel panel, bool isOpen)
    {
        openPanelsCount = isOpen ? openPanelsCount + 1 : Mathf.Max(0, openPanelsCount - 1);
    }

    public void CloseAllPanels()
    {
        foreach (UIPanel panel in allPanels)
            if (panel.IsOpen) panel.Close();
    }
}
