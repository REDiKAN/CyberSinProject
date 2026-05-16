using System;
using DialogueSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Novel
{
    public class NovellInputManager
    {
        public event Action OnUserAdvanceInput;

        private readonly VisualElement _root;
        private bool _isAdvanceInputEnabled;

        public NovellInputManager(VisualElement root)
        {
            _root = root;
            RegisterClickHandler();
        }

        public void SetAdvanceInputEnabled(bool enabled)
        {
            _isAdvanceInputEnabled = enabled;
            DialogueInputUtility.SetInputEnabled(enabled);
        }

        public void CheckDialogueAdvanceInput()
        {
            if (DialogueInputUtility.CheckAdvanceInput())
                OnUserAdvanceInput?.Invoke();
        }

        public void Unregister()
        {
            if (_root != null)
                _root.UnregisterCallback<PointerUpEvent>(OnRootPointerUp);
        }

        private void RegisterClickHandler()
        {
            if (_root == null) return;
            _root.UnregisterCallback<PointerUpEvent>(OnRootPointerUp);
            _root.RegisterCallback<PointerUpEvent>(OnRootPointerUp);
        }

        private void OnRootPointerUp(PointerUpEvent evt)
        {
            if (evt.target is Button || evt.target is TextField)
                return;

            if (_isAdvanceInputEnabled)
                OnUserAdvanceInput?.Invoke();
        }
    }
}
