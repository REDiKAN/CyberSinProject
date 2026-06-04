using System;
using DialogueSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Messenger
{
    /// <summary>
    /// Управляет вводом пользователя в чате: клики по фону для advance input.
    /// Аналог NovellInputManager.
    /// </summary>
    public class ChatInputManager
    {
        public event Action OnUserAdvanceInput;

        private readonly VisualElement _root;
        private bool _isAdvanceInputEnabled;

        public ChatInputManager(VisualElement root)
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
            // Проверяем всю цепочку родителей: если кликнули в кнопку или её содержимое
            var target = evt.target as VisualElement;
            while (target != null)
            {
                if (target is Button || target is TextField)
                    return;
                target = target.parent;
            }

            if (_isAdvanceInputEnabled)
                OnUserAdvanceInput?.Invoke();
        }
    }
}
