#if UNITY_EDITOR

using System.Collections.Generic;
using UnityEngine.UIElements;
using UnityEditor.Experimental.GraphView;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// Контроллер оптимизации видимости текстовых превью в узлах графа на основе уровня детализации (LOD).
    /// Скрывает Label-элементы при сильном отдалении (низкий зум) для снижения нагрузки на layout-пайплайн UI Toolkit.
    /// Использует гистерезис для предотвращения мерцания при масштабировании около пороговых значений.
    /// Обновление выполняется пакетно через graphView.schedule, а не в каждом кадре.
    /// </summary>
    public sealed class GraphViewTextLOD
    {
        private readonly GraphView _graphView;
        private readonly HashSet<VisualElement> _trackedElements;
        private readonly HashSet<VisualElement> _hiddenElements;
        private float _hideThreshold;
        private float _showThreshold;
        private bool _isEnabled;

        private static readonly string[] TargetClasses = new[]
        {
            "speech-text-preview",
            "option-text-preview",
            "debug-log-preview",
            "debug-warning-preview",
            "debug-error-preview",
            "note-preview"
        };

        /// <summary>
        /// Инициализирует новый экземпляр контроллера LOD для указанного графа.
        /// </summary>
        /// <param name="graphView">Экземпляр GraphView для управления.</param>
        public GraphViewTextLOD(GraphView graphView)
        {
            _graphView = graphView ?? throw new System.ArgumentNullException(nameof(graphView));
            _trackedElements = new HashSet<VisualElement>();
            _hiddenElements = new HashSet<VisualElement>();
            _isEnabled = true;

            LoadSettings();
            CacheTextElements();

            UnityEngine.Debug.Log($"[TextLOD] Initialized. Tracked elements: {_trackedElements.Count}, Enabled: {_isEnabled}, Hide: {_hideThreshold}, Show: {_showThreshold}");

            _graphView.schedule.Execute(UpdateVisibility).Every(100);
        }

        /// <summary>
        /// Загружает текущие пороги из DialogueSettingsData.
        /// </summary>
        private void LoadSettings()
        {
            var settings = LoadDialogueSettings();
            if (settings != null)
            {
                _isEnabled = settings.UI.EnableTextLOD;
                _hideThreshold = settings.UI.TextLODHideThreshold;
                _showThreshold = settings.UI.TextLODShowThreshold;
            }
        }

        /// <summary>
        /// Обновляет пороги видимости. Вызывается при изменении настроек.
        /// </summary>
        /// <param name="hideThreshold">Масштаб для скрытия текста.</param>
        /// <param name="showThreshold">Масштаб для показа текста (гистерезис).</param>
        public void SetThresholds(float hideThreshold, float showThreshold)
        {
            _hideThreshold = hideThreshold;
            _showThreshold = showThreshold;
        }

        /// <summary>
        /// Включает или отключает систему LOD.
        /// </summary>
        /// <param name="enabled">True для включения, false для отключения и восстановления видимости.</param>
        public void SetEnabled(bool enabled)
        {
            if (_isEnabled == enabled) return;
            _isEnabled = enabled;

            if (!_isEnabled)
                RestoreAllVisible();
        }

        /// <summary>
        /// Сканирует граф и кеширует ссылки на текстовые Label по целевым CSS-классам.
        /// Должен вызываться при добавлении/удалении узлов.
        /// </summary>
        public void InvalidateCache() => CacheTextElements();

        /// <summary>
        /// Восстанавливает видимость всем скрытым элементам и очищает внутренние коллекции.
        /// Вызывается при отключении LOD или очистке графа.
        /// </summary>
        public void Cleanup()
        {
            RestoreAllVisible();
            _trackedElements.Clear();
            _hiddenElements.Clear();
        }

        private void CacheTextElements()
        {
            _trackedElements.Clear();
            _hiddenElements.Clear();

            foreach (var className in TargetClasses)
            {
                var labels = _graphView.Query<Label>(className: className).Build();

                foreach (var label in labels)
                    if (label != null)
                        _trackedElements.Add(label);
            }
        }

        private void UpdateVisibility()
        {
            if (!_isEnabled) return;

            var scale = _graphView.viewTransform.scale.x;
            var shouldHide = scale <= _hideThreshold;
            var shouldShow = scale >= _showThreshold;

            if (!shouldHide && !shouldShow) return;

            foreach (var element in _trackedElements)
            {
                if (element == null || element.parent == null) continue;

                if (shouldHide && element.style.display != DisplayStyle.None)
                {
                    element.style.display = DisplayStyle.None;
                    _hiddenElements.Add(element);
                }
                else if (shouldShow && _hiddenElements.Contains(element))
                {
                    element.style.display = DisplayStyle.Flex;
                    _hiddenElements.Remove(element);
                }
            }
        }

        private void RestoreAllVisible()
        {
            foreach (var element in _hiddenElements)
                if (element != null && element.parent != null)
                    element.style.display = DisplayStyle.Flex;
            _hiddenElements.Clear();
        }

        private static DialogueSettingsData LoadDialogueSettings()
        {
            var guids = UnityEditor.AssetDatabase.FindAssets("t:DialogueSettingsData");
            UnityEngine.Debug.Log($"[TextLOD] FindAssets result: {guids.Length} files found");

            if (guids.Length > 0)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                UnityEngine.Debug.Log($"[TextLOD] Loading settings from: {path}");
                return UnityEditor.AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(path);
            }
            UnityEngine.Debug.LogWarning("[TextLOD] DialogueSettingsData NOT FOUND!");
            return null;
        }
    }
}

#endif