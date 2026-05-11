#if UNITY_EDITOR

using System.Collections.Generic;
using UnityEngine.UIElements;
using UnityEditor.Experimental.GraphView;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// ���������� ����������� ��������� ��������� ������ � ����� ����� �� ������ ������ ����������� (LOD).
    /// �������� Label-�������� ��� ������� ��������� (������ ���) ��� �������� �������� �� layout-�������� UI Toolkit.
    /// ���������� ���������� ��� �������������� �������� ��� ��������������� ����� ��������� ��������.
    /// ���������� ����������� ������� ����� graphView.schedule, � �� � ������ �����.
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
        /// �������������� ����� ��������� ����������� LOD ��� ���������� �����.
        /// </summary>
        /// <param name="graphView">��������� GraphView ��� ����������.</param>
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
        /// ��������� ������� ������ �� DialogueSettingsData.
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
        /// ��������� ������ ���������. ���������� ��� ��������� ��������.
        /// </summary>
        /// <param name="hideThreshold">������� ��� ������� ������.</param>
        /// <param name="showThreshold">������� ��� ������ ������ (����������).</param>
        public void SetThresholds(float hideThreshold, float showThreshold)
        {
            _hideThreshold = hideThreshold;
            _showThreshold = showThreshold;
        }

        /// <summary>
        /// �������� ��� ��������� ������� LOD.
        /// </summary>
        /// <param name="enabled">True ��� ���������, false ��� ���������� � �������������� ���������.</param>
        public void SetEnabled(bool enabled)
        {
            if (_isEnabled == enabled) return;
            _isEnabled = enabled;

            if (!_isEnabled)
                RestoreAllVisible();
        }

        /// <summary>
        /// ��������� ���� � �������� ������ �� ��������� Label �� ������� CSS-�������.
        /// ������ ���������� ��� ����������/�������� �����.
        /// </summary>
        public void InvalidateCache() => CacheTextElements();

        /// <summary>
        /// ��������������� ��������� ���� ������� ��������� � ������� ���������� ���������.
        /// ���������� ��� ���������� LOD ��� ������� �����.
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

            var scale = _graphView.contentContainer.resolvedStyle.scale.value.x;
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