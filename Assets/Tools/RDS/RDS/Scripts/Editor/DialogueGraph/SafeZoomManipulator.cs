using System;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;
using UnityEditor.Experimental.GraphView;

/// <summary>
/// Безопасный манипулятор зума для GraphView.
/// Архитектура: Динамически читает лимиты из DialogueSettingsData,
/// предотвращает NaN/Infinity в матрице трансформации и гарантирует 
/// масштабирование строго к позиции курсора мыши (Focal Point Zoom).
/// </summary>
public class SafeZoomManipulator : Manipulator
{
    #region Constants & Fields
    private readonly GraphView _graphView;
    private float _minScale = 0.1f;
    private float _maxScale = 4.0f;

    private const float ZOOM_SPEED = 0.05f;
    private const float MIN_ZOOM_STEP = 0.5f;
    private const float MAX_ZOOM_STEP = 2.0f;

    // Дебаунсинг логирования
    private float _lastLoggedScale = -1f;
    private const float LOG_THRESHOLD = 0.01f;
    #endregion

    public SafeZoomManipulator(GraphView graphView)
    {
        _graphView = graphView ?? throw new ArgumentNullException(nameof(graphView));
        LoadZoomLimits();
    }

    /// <summary>
    /// Загружает и валидирует лимиты зума из DialogueSettingsData.
    /// </summary>
    private void LoadZoomLimits()
    {
        string[] guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            var settings = AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(path);
            if (settings != null)
            {
                float min = Mathf.Clamp(settings.UI.MinZoomScale, 0.01f, 0.9f);
                float max = Mathf.Clamp(settings.UI.MaxZoomScale, 1.1f, 20.0f);

                _minScale = min < max ? min : 0.1f;
                _maxScale = min < max ? max : 4.0f;
                return;
            }
        }
        _minScale = 0.1f;
        _maxScale = 4.0f;
    }

    protected override void RegisterCallbacksOnTarget()
    {
        target.RegisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown);
    }

    protected override void UnregisterCallbacksFromTarget()
    {
        target.UnregisterCallback<WheelEvent>(OnWheel, TrickleDown.TrickleDown);
    }

    private void OnWheel(WheelEvent evt)
    {
        evt.StopPropagation();

        // 1. Вычисляем множитель зума
        float zoomFactor = 1.0f + (-evt.delta.y * ZOOM_SPEED);
        zoomFactor = Mathf.Clamp(zoomFactor, MIN_ZOOM_STEP, MAX_ZOOM_STEP);

        // 2. Рассчитываем новый масштаб
        float currentScale = _graphView.viewTransform.scale.x;
        float newScale = currentScale * zoomFactor;
        newScale = Mathf.Clamp(newScale, _minScale, _maxScale);

        // 3. Защита от NaN/Infinity
        if (float.IsNaN(newScale) || float.IsInfinity(newScale))
        {
            Debug.LogWarning("[SafeZoomManipulator] Invalid scale detected, resetting to 1.0");
            newScale = 1.0f;
        }

        // === ИСПРАВЛЕННАЯ ЛОГИКА: ЗУМ К КУРСОРУ (Focal Point Algorithm) ===
        Vector2 mousePos = evt.localMousePosition;
        Vector3 currentPosition = _graphView.viewTransform.position;

        // Шаг 1: Определяем точку в пространстве контента, которая сейчас находится под курсором
        Vector2 focalPointInContent = (mousePos - (Vector2)currentPosition) / currentScale;

        // Шаг 2: Вычисляем новую позицию так, чтобы эта точка осталась строго под курсором после масштабирования
        Vector2 newPosition = mousePos - focalPointInContent * newScale;

        // Защита от некорректных координат
        if (float.IsNaN(newPosition.x) || float.IsNaN(newPosition.y))
        {
            Debug.LogWarning("[SafeZoomManipulator] Invalid position detected, skipping frame");
            return;
        }

        // 4. Применяем трансформацию к GraphView
        Vector3 scaleVector = new Vector3(newScale, newScale, 1f);
        _graphView.UpdateViewTransform(newPosition, scaleVector);

        // 5. Логирование с дебаунсингом
        if (Mathf.Abs(newScale - _lastLoggedScale) > LOG_THRESHOLD)
        {
            _lastLoggedScale = newScale;
            Debug.Log($"[SafeZoomManipulator] Zoom Scale: {newScale:F2}x");
        }
    }
}