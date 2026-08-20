using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FGUIStarter
{
    public class CustomButton : Button
    {
        [Header("Configuración de Hundimiento Visual")]
        [Tooltip("Contenedor hijo que se hunde (texto, íconos). Si está vacío, busca automáticamente.")]
        [SerializeField] private RectTransform contentRoot;
        [SerializeField] private float pushDepth = 6f;

        private Vector2 originalPos;
        private bool isInitialized;

        protected override void Awake()
        {
            base.Awake();
            InitializeVisuals();
        }

        private void InitializeVisuals()
        {
            if (isInitialized) return;

            if (contentRoot == null)
            {
                // Busca un hijo que no sea el propio transform del botón
                if (transform.childCount > 0)
                {
                    contentRoot = transform.GetChild(0) as RectTransform;
                }
                else
                {
                    var tmp = GetComponentInChildren<TextMeshProUGUI>();
                    if (tmp != null) contentRoot = tmp.rectTransform;
                }
            }

            if (contentRoot != null)
            {
                originalPos = contentRoot.anchoredPosition;
            }

            isInitialized = true;
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            InitializeVisuals();

            if (contentRoot == null) return;

            if (state == SelectionState.Pressed)
            {
                contentRoot.anchoredPosition = originalPos - new Vector2(0f, pushDepth);
            }
            else
            {
                contentRoot.anchoredPosition = originalPos;
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (contentRoot != null)
            {
                contentRoot.anchoredPosition = originalPos;
            }
        }
    }
}