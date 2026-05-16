using System;
using System.Collections;
using CustomLogger;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Novel
{
    public class NovellOptionsManager
    {
        public event Action OnOptionsShown;
        public event Action<int, string> OnOptionSelected;

        private readonly VisualElement _optionContainer;
        private readonly MonoBehaviour _coroutineRunner;
        private readonly Action _onShowPanel;
        private readonly Action _onHidePanel;

        public NovellOptionsManager(MonoBehaviour coroutineRunner, VisualElement optionContainer, Action onShowPanel = null, Action onHidePanel = null)
        {
            _coroutineRunner = coroutineRunner;
            _optionContainer = optionContainer;
            _onShowPanel = onShowPanel;
            _onHidePanel = onHidePanel;
        }

        public void ShowOptions(params string[] options)
        {
            if (options == null || options.Length == 0)
            {
                CUL.LogWarning("[OptionsManager] ShowOptions received NULL or empty options array!");
                return;
            }
            _coroutineRunner.StartCoroutine(ShowOptionsRoutine(options));
        }

        public void HideOptionsPanel()
        {
            if (_optionContainer != null)
            {
                _optionContainer.RemoveFromClassList("OptionBarVisible");
                _optionContainer.AddToClassList("OptionBarHidden");
            }
            _onHidePanel?.Invoke();
        }

        public void ClearAllOptions()
        {
            _optionContainer?.Clear();
        }

        public void SetOptionsInputEnabled(bool enabled)
        {
            _optionContainer?.SetEnabled(enabled);
        }

        private IEnumerator ShowOptionsRoutine(string[] options)
        {
            if (_optionContainer == null)
            {
                CUL.LogError("[OptionsManager] CRITICAL: _optionContainer is NULL! Buttons cannot be created.");
                yield break;
            }

            ClearAllOptions();

            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                string optionText = options[i];

                var btn = CreateOptionButton(optionText, () =>
                {
                    HideOptionsPanel();
                    OnOptionSelected?.Invoke(index, optionText);
                });
            }

            ShowOptionsPanel();
            OnOptionsShown?.Invoke();
            yield break;
        }

        private Button CreateOptionButton(string buttonText, Action onClick)
        {
            try
            {
                var button = new Button(onClick)
                {
                    text = buttonText
                };

                button.style.marginBottom = 12f;
                button.style.flexGrow = 1;
                button.AddToClassList("OptionButtonStyle");

                _optionContainer.Add(button);
                return button;
            }
            catch (Exception ex)
            {
                CUL.LogError("[OptionsManager] CreateOptionButton EXCEPTION: " + ex.Message);
                return null;
            }
        }

        private void ShowOptionsPanel()
        {
            if (_optionContainer != null)
            {
                _optionContainer.style.flexDirection = FlexDirection.Column;
                _optionContainer.RemoveFromClassList("OptionBarHidden");
                _optionContainer.AddToClassList("OptionBarVisible");
            }
            _onShowPanel?.Invoke();
        }
    }
}
