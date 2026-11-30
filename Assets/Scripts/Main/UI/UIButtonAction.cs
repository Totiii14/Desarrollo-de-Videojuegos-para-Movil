using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Botón que abre, cierra o alterna paneles, configurado desde el Inspector
[RequireComponent(typeof(Button))]
public class UIButtonAction : MonoBehaviour
{
    public enum PanelActionType
    {
        OpenPanel,
        ClosePanel,
        TogglePanel,
        CloseAllPanels
    }

    [Serializable]
    public struct PanelCommand
    {
        public PanelActionType action;
        [Tooltip("Panel destino. Se ignora con CloseAllPanels.")]
        public UIPanel targetPanel;
    }

    [Header("Acciones de Paneles")]
    [SerializeField] private List<PanelCommand> panelCommands = new List<PanelCommand>();

    void Awake()
    {
        GetComponent<Button>().onClick.AddListener(ExecuteCommands);
    }

    private void ExecuteCommands()
    {
        foreach (PanelCommand cmd in panelCommands)
        {
            switch (cmd.action)
            {
                case PanelActionType.OpenPanel:
                    if (cmd.targetPanel != null) cmd.targetPanel.Open();
                    break;
                case PanelActionType.ClosePanel:
                    if (cmd.targetPanel != null) cmd.targetPanel.Close();
                    break;
                case PanelActionType.TogglePanel:
                    if (cmd.targetPanel != null) cmd.targetPanel.Toggle();
                    break;
                case PanelActionType.CloseAllPanels:
                    if (UIManager.Instance != null) UIManager.Instance.CloseAllPanels();
                    break;
            }
        }
    }
}
