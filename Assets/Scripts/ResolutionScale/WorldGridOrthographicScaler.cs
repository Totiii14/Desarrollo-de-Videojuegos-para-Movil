using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class WorldGridOrthographicScaler : MonoBehaviour
{
    public enum FitMode { AdjustCameraOrthographicSize, ScaleGridRoot }
    public enum BoundsSource { MatrixSpacing, ChildRendererBounds }

    [Header("Dependencias (Inyección Estricta)")]
    [SerializeField] private Camera _targetCamera;
    [SerializeField] private Transform _gridRoot;

    [Header("Configuración de Ajuste")]
    [SerializeField] private FitMode _fitMode = FitMode.AdjustCameraOrthographicSize;
    [SerializeField] private BoundsSource _boundsSource = BoundsSource.MatrixSpacing;

    [Header("Datos Analíticos (MatrixSpacing)")]
    [SerializeField] private int _columns = 8;
    [SerializeField] private int _rows = 8;
    [SerializeField] private float _spacingX = 1.1f;
    [SerializeField] private float _spacingY = 1.1f;

    [Header("Márgenes y Desplazamiento")]
    [Range(0f, 0.9f)][SerializeField] private float _horizontalPadding = 0.1f;
    [Range(0f, 0.9f)][SerializeField] private float _verticalPadding = 0.15f;
    [Tooltip("Desplaza el centro visual de la cámara en el eje Y (Unidades de Mundo). Valores positivos suben la cámara (bajan la grilla en pantalla).")]
    [SerializeField] private float _verticalCenterOffset = 0f;

    [Header("Límites de Seguridad (Clamp)")]
    [SerializeField] private float _minOrthoSize = 1f;
    [SerializeField] private float _maxOrthoSize = 50f;
    [SerializeField] private float _minGridScale = 0.05f;
    [SerializeField] private float _maxGridScale = 10f;
    [SerializeField] private float _referenceOrthoSize = 5f;

    [Header("Reacción de Pantalla")]
    [SerializeField] private bool _autoRefitOnScreenChange = false;

    public event Action OnGridFitted;
    public bool HasFitted { get; private set; }

    private readonly List<SpriteRenderer> _cachedRenderers = new List<SpriteRenderer>(64);

    private void OnEnable()
    {
        if (_autoRefitOnScreenChange)
        {
            ScreenChangeWatcher.OnScreenChanged += HandleScreenChanged;
        }
    }

    private void OnDisable()
    {
        ScreenChangeWatcher.OnScreenChanged -= HandleScreenChanged;
    }



    private void HandleScreenChanged()
    {
        if (HasFitted) FitGridToScreen();
    }





    [ContextMenu("Recalculate Fit")]
    public void FitGridToScreen()
    {
        if (!ValidateDependencies()) return;

        GridDimensions dims = ComputeGridDimensions();
        if (dims.UnscaledWidth <= 0f || dims.UnscaledHeight <= 0f)
        {
            Debug.LogWarning("[GridScaler] Dimensiones inválidas. Fit abortado.", this);
            return;
        }

        if (_fitMode == FitMode.AdjustCameraOrthographicSize)
            FitByAdjustingCamera(dims);
        else
            FitByScalingGridRoot(dims);

        HasFitted = true;
        OnGridFitted?.Invoke();
    }




    private bool ValidateDependencies()
    {
        if (_targetCamera == null || !_targetCamera.orthographic) return false;
        if (_gridRoot == null) return false;
        return true;
    }




    private GridDimensions ComputeGridDimensions()
    {
        if (_boundsSource == BoundsSource.MatrixSpacing)
        {
            float rawWidth = _columns * _spacingX;
            float rawHeight = _rows * _spacingY;
            float scaleX = SafeScale(_gridRoot.lossyScale.x);
            float scaleY = SafeScale(_gridRoot.lossyScale.y);

            return new GridDimensions(_gridRoot.position, rawWidth * scaleX, rawHeight * scaleY, rawWidth, rawHeight);
        }

        Vector3 previousScale = _gridRoot.localScale;
        _gridRoot.localScale = Vector3.one;

        _cachedRenderers.Clear();
        _gridRoot.GetComponentsInChildren(false, _cachedRenderers);

        if (_cachedRenderers.Count == 0)
        {
            _gridRoot.localScale = previousScale;
            return default;
        }

        Bounds bounds = _cachedRenderers[0].bounds;
        for (int i = 1; i < _cachedRenderers.Count; i++)
        {
            bounds.Encapsulate(_cachedRenderers[i].bounds);
        }

        float sx = SafeScale(previousScale.x);
        float sy = SafeScale(previousScale.y);

        _gridRoot.localScale = previousScale; 

        return new GridDimensions(bounds.center, bounds.size.x * sx, bounds.size.y * sy, bounds.size.x, bounds.size.y);
    }




    private static float SafeScale(float scale) => Mathf.Approximately(scale, 0f) ? 1f : Mathf.Abs(scale);



    private void FitByAdjustingCamera(GridDimensions dims)
    {
        float targetVisWidth = dims.WorldWidth / (1f - _horizontalPadding);
        float targetVisHeight = dims.WorldHeight / (1f - _verticalPadding);

        float orthoByHeight = targetVisHeight * 0.5f;
        float orthoByWidth = (targetVisWidth * 0.5f) / _targetCamera.aspect;

        _targetCamera.orthographicSize = Mathf.Clamp(
            Mathf.Max(orthoByHeight, orthoByWidth), _minOrthoSize, _maxOrthoSize);

        Vector3 camPos = _targetCamera.transform.position;
        camPos.x = dims.WorldCenter.x;
        camPos.y = dims.WorldCenter.y + _verticalCenterOffset;
        _targetCamera.transform.position = camPos;
    }




    private void FitByScalingGridRoot(GridDimensions dims)
    {
        float visibleHeight = _referenceOrthoSize * 2f;
        float visibleWidth = visibleHeight * _targetCamera.aspect;

        float availableHeight = visibleHeight * (1f - _verticalPadding);
        float availableWidth = visibleWidth * (1f - _horizontalPadding);

        float scaleByHeight = availableHeight / dims.UnscaledHeight;
        float scaleByWidth = availableWidth / dims.UnscaledWidth;

        float uniformScale = Mathf.Clamp(
            Mathf.Min(scaleByHeight, scaleByWidth), _minGridScale, _maxGridScale);

        float preservedZ = Mathf.Approximately(_gridRoot.localScale.z, 0f) ? 1f : _gridRoot.localScale.z;
        _gridRoot.localScale = new Vector3(uniformScale, uniformScale, preservedZ);

        // Recentrado de precisión.
        GridDimensions postScaleDims = ComputeGridDimensions();
        Vector3 delta = new Vector3(
            _targetCamera.transform.position.x - postScaleDims.WorldCenter.x,
            _targetCamera.transform.position.y - postScaleDims.WorldCenter.y,
            0f);

        _gridRoot.position += delta;
    }

    private readonly struct GridDimensions
    {
        public readonly Vector3 WorldCenter;
        public readonly float WorldWidth;
        public readonly float WorldHeight;
        public readonly float UnscaledWidth;
        public readonly float UnscaledHeight;

        public GridDimensions(Vector3 worldCenter, float worldWidth, float worldHeight, float unscaledWidth, float unscaledHeight)
        {
            WorldCenter = worldCenter;
            WorldWidth = worldWidth;
            WorldHeight = worldHeight;
            UnscaledWidth = unscaledWidth;
            UnscaledHeight = unscaledHeight;
        }
    }
}