using System;
using System.Collections;
using CustomLogger;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Messenger
{
    /// <summary>
    /// Управляет панелью опций (кнопками выбора) в чате.
    /// Аналог NovellOptionsManager.
    /// </summary>
    public class ChatOptionsManager
    {
        public event Action OnOptionsShown;
        public event Action<int, string> OnOptionSelected;

        private readonly VisualElement _optionContainer;
        private readonly VisualElement _contentContainer;
        private readonly MonoBehaviour _coroutineRunner;
        private readonly ChatResourceManager _resourceManager;

        public ChatOptionsManager(
            MonoBehaviour coroutineRunner,
            VisualElement optionContainer,
            VisualElement contentContainer,
            ChatResourceManager resourceManager)
        {
            _coroutineRunner = coroutineRunner;
            _optionContainer = optionContainer;
            _contentContainer = contentContainer;
            _resourceManager = resourceManager;
        }

        public void ShowOptions(params string[] options)
        {
            if (options == null || options.Length == 0)
            {
                CUL.LogWarning("[ChatOptionsManager] ShowOptions received null or empty options array!");
                return;
            }
            _coroutineRunner.StartCoroutine(ShowOptionsRoutine(options));
        }

        public void HideOptionsPanel()
        {
            _contentContainer?.RemoveFromClassList("ChatUI-UserMessageSelect");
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
                CUL.LogError("[ChatOptionsManager] CRITICAL: optionContainer is NULL! Buttons cannot be created.");
                yield break;
            }

            ClearAllOptions();

            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                string optionText = options[i];
                CreateOptionButton(optionText, () =>
                {
                    HideOptionsPanel();
                    ClearAllOptions();
                    OnOptionSelected?.Invoke(index, optionText);
                });
            }

            _contentContainer?.AddToClassList("ChatUI-UserMessageSelect");
            OnOptionsShown?.Invoke();
            yield break;
        }

        private void CreateOptionButton(string buttonText, Action onClick)
        {
            try
            {
                // Пробуем загрузить шаблон из ресурсов
                var template = _resourceManager?.LoadTemplate("UI/ReplyButton");

                VisualElement button;
                if (template != null)
                {
                    button = new OptionButtonElement(template, buttonText, onClick);
                }
                else
                {
                    // Fallback: создаём простую кнопку программно
                    button = new Button(onClick)
                    {
                        text = buttonText
                    };
                    button.AddToClassList("ChatUI-OptionButtonStyle");
                }

                button.style.marginBottom = 12f;
                button.style.flexGrow = 1;
                _optionContainer.Add(button);
            }
            catch (Exception ex)
            {
                CUL.LogError("[ChatOptionsManager] CreateOptionButton EXCEPTION: " + ex.Message);
            }
        }
    }
}
