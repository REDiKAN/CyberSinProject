#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    public sealed class KeyboardPanManipulator : Manipulator
    {
        private readonly GraphView _graphView;
        private readonly Func<float> _getPanStep;
        private readonly Func<bool> _isNavigationBlocked;
        private readonly Func<float> _getRepeatInterval;

        private readonly HashSet<KeyCode> _heldKeys = new HashSet<KeyCode>(4);
        private bool _isScheduleActive;

        private static readonly HashSet<KeyCode> _validKeys = new HashSet<KeyCode>
        {
            KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.Comma, KeyCode.Period
        };

        public KeyboardPanManipulator(GraphView graphView, Func<float> getPanStep, Func<bool> isNavigationBlocked, Func<float> getRepeatInterval)
        {
            _graphView = graphView ?? throw new ArgumentNullException(nameof(graphView));
            _getPanStep = getPanStep ?? throw new ArgumentNullException(nameof(getPanStep));
            _isNavigationBlocked = isNavigationBlocked ?? throw new ArgumentNullException(nameof(isNavigationBlocked));
            _getRepeatInterval = getRepeatInterval ?? throw new ArgumentNullException(nameof(getRepeatInterval));
        }

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            target.RegisterCallback<KeyUpEvent>(OnKeyUp, TrickleDown.TrickleDown);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            target.UnregisterCallback<KeyUpEvent>(OnKeyUp, TrickleDown.TrickleDown);
            _heldKeys.Clear();
            _isScheduleActive = false;
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (!_validKeys.Contains(evt.keyCode)) return;
            if (_isNavigationBlocked()) return;

            evt.StopPropagation();
            _heldKeys.Add(evt.keyCode);

            if (!_isScheduleActive)
            {
                _isScheduleActive = true;
                ApplyPanStep();
                target.schedule.Execute(UpdatePanLoop).Every((long)(_getRepeatInterval() * 1000f));
            }
        }

        private void OnKeyUp(KeyUpEvent evt)
        {
            if (!_validKeys.Contains(evt.keyCode)) return;
            _heldKeys.Remove(evt.keyCode);
        }

        private void UpdatePanLoop()
        {
            if (_heldKeys.Count == 0 || _isNavigationBlocked())
            {
                _isScheduleActive = false;
                return;
            }
            ApplyPanStep();
        }

        private void ApplyPanStep()
        {
            float baseStep = _getPanStep();
            if (baseStep <= 0f) return;

            float currentScale = _graphView.viewTransform.scale.x;
            float visualStep = baseStep / currentScale;

            Vector3 currentPosition = _graphView.viewTransform.position;
            float deltaX = 0f;

            if (_heldKeys.Contains(KeyCode.LeftArrow) || _heldKeys.Contains(KeyCode.Comma))
                deltaX += visualStep;

            if (_heldKeys.Contains(KeyCode.RightArrow) || _heldKeys.Contains(KeyCode.Period))
                deltaX -= visualStep;

            if (Mathf.Approximately(deltaX, 0f)) return;

            Vector3 newPosition = currentPosition + new Vector3(deltaX, 0f, 0f);
            _graphView.UpdateViewTransform(newPosition, _graphView.viewTransform.scale);
        }
    }
}
#endif