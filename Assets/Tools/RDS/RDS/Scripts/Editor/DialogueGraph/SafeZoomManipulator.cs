using System;
using System.Diagnostics;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.Experimental.GraphView;

/// <summary>
/// SafeZoomManipulator - оптимизированный Manipulator для GraphView
/// </summary>
public class SafeZoomManipulator : Manipulator
{
    #region Constants & Fields
    private readonly GraphView _graphView;
    private float _minScale = 0.1f;
    private float _maxScale = 4.0f;
    private bool _isZoomEnabled = true;

    private const float ZOOM_SPEED = 0.05f;
    private const float MIN_ZOOM_STEP = 0.5f;
    private const float MAX_ZOOM_STEP = 2.0f;

    private float _lastZoomTime;
    private const float ZOOM_MIN_INTERVAL = 0.016f;

    private Vector2 _pendingPosition;
    private Vector3 _pendingScale;
    private bool _zoomScheduled;
    #endregion

    #region Cache
    private static float? _cachedMinScale;
    private static float? _cachedMaxScale;
    private static bool? _cachedIsZoomEnabled;
    private static DialogueSettingsData _cachedSettingsInstance;
    private static bool _cacheValid;
    #endregion

    #region Constructors
    /// <summary>
    /// Инициализирует манипулятор и загружает лимиты зума.
    /// </summary>
    public SafeZoomManipulator(GraphView graphView)
    {
        _graphView = graphView ?? throw new ArgumentNullException(nameof(graphView));
        LoadZoomLimits();
    }
    #endregion

    #region Zoom Limits Loading
    /// <summary>
    /// Загружает настройки зума из DialogueSettingsData с использованием статического кеша.
    /// Потокобезопасно только для main thread (Editor context).
    /// </summary>
    private void LoadZoomLimits()
    {
        if (_cacheValid && _cachedMinScale.HasValue && _cachedMaxScale.HasValue && _cachedIsZoomEnabled.HasValue)
        {
            _minScale = _cachedMinScale.Value;
            _maxScale = _cachedMaxScale.Value;
            _isZoomEnabled = _cachedIsZoomEnabled.Value;
            return;
        }

        string[] guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            var settings = AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(path);

            if (settings != null)
            {
                float min = Mathf.Clamp(settings.UI.MinZoomScale, 0.01f, 0.9f);
                float max = Mathf.Clamp(settings.UI.MaxZoomScale, 1.1f, 20.0f);
                bool enabled = settings.UI.EnableZoom;

                if (min >= max)
                {
                    _minScale = 0.1f;
                    _maxScale = 4.0f;
                }
                else
                {
                    _minScale = min;
                    _maxScale = max;
                }

                _isZoomEnabled = enabled;

                _cachedMinScale = _minScale;
                _cachedMaxScale = _maxScale;
                _cachedIsZoomEnabled = enabled;
                _cachedSettingsInstance = settings;
                _cacheValid = true;
                return;
            }
        }

        _minScale = 0.1f;
        _maxScale = 4.0f;
        _isZoomEnabled = true;
    }

    /// <summary>
    /// Инвалидирует кеш настроек зума.
    /// </summary>
    public static void ClearZoomCache()
    {
        _cacheValid = false;
        _cachedSettingsInstance = null;
        _cachedMinScale = null;
        _cachedMaxScale = null;
        _cachedIsZoomEnabled = null;
    }
    #endregion

    #region Callbacks Registration
    protected override void RegisterCallbacksOnTarget() => target.RegisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown);
    protected override void UnregisterCallbacksFromTarget() => target.UnregisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown);
    #endregion

    #region Zoom Logic
    private void OnWheel(WheelEvent evt)
    {
        evt.StopPropagation();

        if (!_isZoomEnabled)
            return;

        float now = (float)EditorApplication.timeSinceStartup;
        if (now - _lastZoomTime < ZOOM_MIN_INTERVAL)
            return;
        _lastZoomTime = now;

        float zoomFactor = 1.0f + (-evt.delta.y * ZOOM_SPEED);
        zoomFactor = Mathf.Clamp(zoomFactor, MIN_ZOOM_STEP, MAX_ZOOM_STEP);

        float currentScale = _graphView.viewTransform.scale.x;
        float newScale = currentScale * zoomFactor;
        newScale = Mathf.Clamp(newScale, _minScale, _maxScale);

        if (float.IsNaN(newScale) || float.IsInfinity(newScale))
            newScale = 1.0f;

        Vector2 mousePos = evt.localMousePosition;
        Vector3 currentPosition = _graphView.viewTransform.position;
        Vector2 focalPointInContent = (mousePos - (Vector2)currentPosition) / currentScale;
        Vector2 newPosition = mousePos - focalPointInContent * newScale;

        if (float.IsNaN(newPosition.x) || float.IsNaN(newPosition.y))
            return;

        _pendingPosition = newPosition;
        _pendingScale = new Vector3(newScale, newScale, 1f);

        if (!_zoomScheduled)
        {
            _zoomScheduled = true;
            _graphView.schedule.Execute(ApplyScheduledZoom).ExecuteLater(0);
            LogZoom($"[SafeZoomManipulator] Scheduled Zoom Scale: {newScale:F2}x");
        }
    }

    /// <summary>
    /// Применяет отложенные изменения масштаба. Вызывается ровно 1 раз за кадр.
    /// </summary>
    private void ApplyScheduledZoom()
    {
        _zoomScheduled = false;
        _graphView.UpdateViewTransform(_pendingPosition, _pendingScale);
    }
    #endregion

    #region Diagnostics
    /// <summary>
    /// Условный метод логирования. Полностью удаляется компилятором, 
    /// если символ UNITY_ZOOM_DEBUG не определён в Scripting Define Symbols.
    /// </summary>
    [Conditional("UNITY_ZOOM_DEBUG")]
    private static void LogZoom(string message) => UnityEngine.Debug.Log(message);
    #endregion
}