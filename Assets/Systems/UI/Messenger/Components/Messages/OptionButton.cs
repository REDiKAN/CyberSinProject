using CustomLogger;
using System.Threading.Tasks;
using Systems.Core.Addressables;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Messenger.Components.Messages
{
    [UxmlElement]
    public partial class OptionButton : VisualElement
    {
        protected virtual string BUTTON_TEMPLATE_PATH { get; } = "UI/ReplyButton";

        private Label _textLabel;
        private VisualTreeAsset _uxmlFile;
        private bool _isTemplateLoaded;
        private string _buttonText;

        // Событие клика по кнопке
        public event System.Action OnClick;

        [UxmlAttribute]     
        public VisualTreeAsset uxmlFile
        {
            set 
            {
                if (_uxmlFile == value) return;
                        
                _uxmlFile = value;

                if (_uxmlFile != null) 
                {
                    LoadTemplate(_uxmlFile);
                }
            }
            get 
            {
                return _uxmlFile; 
            }
        }

        public OptionButton()
        {
            // Регистрируем обработчик события прикрепления к панели
            RegisterCallback<AttachToPanelEvent>(OnAttachedToPanelSafe);
            
            // Регистрируем обработчик клика
            RegisterCallback<ClickEvent>(HandleClick);
        }
        
        public OptionButton(VisualTreeAsset uxmlFile)
        {
            LoadTemplate(uxmlFile);
            RegisterCallback<ClickEvent>(HandleClick);
        }

        private void OnAttachedToPanelSafe(AttachToPanelEvent evt)
        {
            UnregisterCallback<AttachToPanelEvent>(OnAttachedToPanelSafe);
            
            if (!_isTemplateLoaded && _uxmlFile == null)
            {
                TryLoadDefaultTemplate();
            }
        }

        public virtual void LoadTemplate(VisualTreeAsset uxmlFileTemplate)
        {
            if (ReferenceEquals(uxmlFileTemplate, null))
            {
                CUL.LogError($"[OptionButton] UXML template is null. Applying Fallback UI.");
                ApplyFallbackUI();
                return;
            }

            if (_isTemplateLoaded)
            {
                Clear();
                _textLabel = null;
            }

            _uxmlFile = uxmlFileTemplate;
            _uxmlFile.CloneTree(this);

            _textLabel = this.Q<Label>("Text");

            if (_textLabel == null)
            {
                CUL.LogWarning("[OptionButton] Label 'Text' not found in UXML. Creating fallback Label.");
                ApplyFallbackUI();
            }


            _isTemplateLoaded = true;
            if (!string.IsNullOrEmpty(_buttonText) && _textLabel != null)
            {
                _textLabel.text = _buttonText;
            }
        }

        /// <summary>
        /// Создает минимально необходимый UI программно, если шаблон не загрузился.
        /// Это гарантирует, что кнопка всегда будет видна и кликабельна.
        /// </summary>
        private void ApplyFallbackUI()
        {
            var background = new VisualElement
            { name = "FallbackBackground" };

            background.style.backgroundColor = new StyleColor(new Color(0.2f, 0.2f, 0.2f, 0.8f));
            background.style.paddingTop = 10;
            background.style.paddingBottom = 10;
            background.style.paddingLeft = 20;
            background.style.paddingRight = 20;
            background.style.flexGrow = 1;
            background.style.justifyContent = Justify.Center;
            background.style.alignItems = Align.Center;

            Add(background);

            _textLabel = new Label("Fallback Text");
            _textLabel.name = "Text";
            _textLabel.style.color = new StyleColor(Color.white);
            _textLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            _textLabel.style.flexGrow = 1;

            background.Add(_textLabel);
        }

        [UxmlAttribute]     
        public string ButtonText
        {
            set 
            {
                _buttonText = value;
                if (_textLabel != null) 
                {
                    _textLabel.text = value;
                }
            }
            get 
            { 
                if (_textLabel != null) 
                    return _textLabel.text;
                
                return _buttonText ?? string.Empty;
            }
        }

        private async void TryLoadDefaultTemplate()
        {
            if (ProjectAssetCache.Instance == null)
            {
                CUL.LogWarning("ProjectAssetCache.Instance is null. Waiting for initialization...");
                
                await LoadTemplateAsync();
                return;
            }

            var template = ProjectAssetCache.Instance.GetAsset<VisualTreeAsset>(BUTTON_TEMPLATE_PATH);
            
            if (template != null)
            {
                LoadTemplate(template);
            }
            else
            {
                RegisterDeferredTemplateLoad();
            }
        }

        private async Task LoadTemplateAsync()
        {
            try
            {
                var cache = await ProjectAssetCache.GetInstanceAsync();
                
                if (cache == null)
                {
                    CUL.LogError("Failed to get ProjectAssetCache instance.");
                    return;
                }
                
                while (!cache.IsInitialized)
                {
                    await Task.Yield();
                }
                
                var template = cache.GetAsset<VisualTreeAsset>(BUTTON_TEMPLATE_PATH);
                
                if (template != null)
                {
                    LoadTemplate(template);
                }
                else
                {
                    CUL.LogWarning($"Template '{BUTTON_TEMPLATE_PATH}' not found in ProjectAssetCache.");
                }
            }
            catch (System.Exception e)
            {
                CUL.LogError($"Error loading template: {e.Message}");
            }
        }

        private void RegisterDeferredTemplateLoad()
        {
            // ПРОВЕРКА: Еще раз убеждаемся, что Instance не null
            if (ProjectAssetCache.Instance == null)
            {
                CUL.LogError("ProjectAssetCache.Instance is null in RegisterDeferredTemplateLoad. This should not happen if TryLoadDefaultTemplate checked it.");
                return;
            }

            // Создаем локальную функцию для обработки события
            void LoadWhenReady()
            {
                // Проверка на случай, если кэш уничтожился во время ожидания
                if (ProjectAssetCache.Instance == null)
                {
                    CUL.LogWarning("ProjectAssetCache.Instance became null while waiting for initialization.");
                    return;
                }

                var deferredTemplate = ProjectAssetCache.Instance.GetAsset<VisualTreeAsset>(BUTTON_TEMPLATE_PATH);
                
                if (deferredTemplate == null)
                {
                    CUL.LogWarning($"Template '{BUTTON_TEMPLATE_PATH}' not found in ProjectAssetCache after initialization.");
                    // Отписываемся, чтобы не висеть в памяти
                    ProjectAssetCache.Instance.Initialized -= LoadWhenReady;
                    return;
                }

                // Отписываемся от события
                ProjectAssetCache.Instance.Initialized -= LoadWhenReady;
                
                // Загружаем шаблон
                LoadTemplate(deferredTemplate);
            }

            // Отписываемся на всякий случай (защита от дубликатов подписки)
            ProjectAssetCache.Instance.Initialized -= LoadWhenReady;
            // Подписываемся
            ProjectAssetCache.Instance.Initialized += LoadWhenReady;
        }

        /// <summary>
        /// Обработчик клика по кнопке
        /// </summary>
        private void HandleClick(ClickEvent evt)
        {
            OnClick?.Invoke();
        }
    }
}