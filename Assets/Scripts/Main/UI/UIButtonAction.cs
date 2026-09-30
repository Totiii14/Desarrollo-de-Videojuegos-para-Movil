using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using DG.Tweening;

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
        [Tooltip("Panel destino. Ignorar si la acción es CloseAllPanels.")]
        public UIPanel targetPanel;
    }

    [Header("Acciones de Paneles (Múltiples)")]
    [SerializeField] private List<PanelCommand> panelCommands = new List<PanelCommand>();

    [Header("Eventos Adicionales")]
    [Tooltip("Permite ejecutar cualquier método público en la escena")]
    [SerializeField] private UnityEvent onButtonClicked;

    [Header("GameFeel")]
    [SerializeField] private bool punchScaleOnClick = false;

    private Button btn;

    void Awake()
    {
        btn = GetComponent<Button>();
        btn.onClick.AddListener(ExecuteCommands);
    }

    private void ExecuteCommands()
    {
        if (punchScaleOnClick)
        {
            transform.DOKill();
            transform.localScale = Vector3.one;
            transform.DOPunchScale(Vector3.one * -0.08f, 0.12f, 1);
        }

        for (int i = 0; i < panelCommands.Count; i++)
        {
            PanelCommand cmd = panelCommands[i];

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

        onButtonClicked?.Invoke();
    }

    void OnDestroy()
    {
        if (btn != null) btn.onClick.RemoveListener(ExecuteCommands);
        transform.DOKill();
    }
}