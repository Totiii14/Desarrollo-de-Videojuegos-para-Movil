using UnityEngine;
using System.Collections.Generic;

// Lleva la cuenta de los paneles abiertos. Si hay alguno, IsUIBlocking es true
// y el carrusel y las flechas de ayuda ignoran los toques.
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    // Propiedad estática de consulta ultra rápida (Zero-Alloc)
    public static bool IsUIBlocking => Instance != null && Instance.openPanelsCount > 0;

    private int openPanelsCount = 0;
    private List<UIPanel> allPanels = new List<UIPanel>();

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    // Cada UIPanel se registra solo al iniciar
    public void RegisterPanel(UIPanel panel)
    {
        if (!allPanels.Contains(panel))
        {
            allPanels.Add(panel);
            panel.OnPanelStateChanged += HandlePanelStateChanged;

            if (panel.IsOpen) openPanelsCount++;
        }
    }

    public void UnregisterPanel(UIPanel panel)
    {
        if (allPanels.Contains(panel))
        {
            panel.OnPanelStateChanged -= HandlePanelStateChanged;
            allPanels.Remove(panel);
        }
    }

    // Suma o resta según el panel se abra o se cierre
    private void HandlePanelStateChanged(UIPanel panel, bool isOpen)
    {
        if (isOpen) openPanelsCount++;
        else openPanelsCount = Mathf.Max(0, openPanelsCount - 1);

        Debug.Log($"[UIManager] Paneles abiertos: {openPanelsCount}. UI Bloqueando: {IsUIBlocking}");
    }

    public void CloseAllPanels()
    {
        foreach (var panel in allPanels)
        {
            if (panel.IsOpen) panel.Close();
        }
    }
}