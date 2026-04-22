using UnityEngine;
using UnityEngine.UIElements;

namespace UI.MobilePhoneMessager.Components.Buttons
{
    [UxmlElement]
    public partial class OptionButton : VisualElement
    {
        protected virtual string BUTTON_TEMPLATE_PATH { get; } = "UI/ReplyButton";
        
        private Label _textLabel;
        private VisualTreeAsset _uxmlFile;
        private bool _isTemplateLoaded = false;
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
            // Отписываемся, чтобы не вызывать повторно
            UnregisterCallback<AttachToPanelEvent>(OnAttachedToPanelSafe);
            
            // Если шаблон еще не загружен и не задан вручную через uxmlFile
            if (!_isTemplateLoaded && _uxmlFile == null)
            {
                TryLoadDefaultTemplate();
            }
        }

        public virtual void LoadTemplate(VisualTreeAsset uxmlFile)
        {
            if (uxmlFile == null)
            {
                Debug.LogWarning($"[OptionButton] UXML template is null.");
                return;
            }

            // Очищаем предыдущее содержимое перед новым клонированием
            if (_isTemplateLoaded)
            {
                Clear();
                _textLabel = null;
            }

            _uxmlFile = uxmlFile;
            _uxmlFile.CloneTree(this);
        
            // Находим элементы по именам
            _textLabel = this.Q<Label>("Text");
        
            _isTemplateLoaded = true;

            // Если текст был задан до загрузки шаблона, применяем его сейчас
            if (!string.IsNullOrEmpty(_buttonText) && _textLabel != null)
            {
                _textLabel.text = _buttonText;
            }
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

        private void TryLoadDefaultTemplate()
        {
            // ПРОВЕРКА: Если кэш еще не создан, не пытаемся его использовать
            if (ProjectAssetCache.Instance == null)
            {
                Debug.LogWarning("[OptionButton] ProjectAssetCache.Instance is null. Cannot load default template yet.");
                
                // В редакторе можно попробовать загрузить через Resources или AssetDatabase, если нужно
                // Но пока просто выходим, чтобы не крашить редактор.
                // Шаблон можно будет задать вручную через инспектор/uxml атрибут.
                return;
            }

            var template = ProjectAssetCache.Instance.GetAsset<VisualTreeAsset>(BUTTON_TEMPLATE_PATH);
            
            if (template != null)
            {
                LoadTemplate(template);
            }
            else
            {
                // Если ассет еще не загружен в кэше, подписываемся на событие инициализации
                RegisterDeferredTemplateLoad();
            }
        }

        private void RegisterDeferredTemplateLoad()
        {
            // ПРОВЕРКА: Еще раз убеждаемся, что Instance не null
            if (ProjectAssetCache.Instance == null)
            {
                Debug.LogError("[OptionButton] ProjectAssetCache.Instance is null in RegisterDeferredTemplateLoad. This should not happen if TryLoadDefaultTemplate checked it.");
                return;
            }

            // Создаем локальную функцию для обработки события
            void LoadWhenReady()
            {
                // Проверка на случай, если кэш уничтожился во время ожидания
                if (ProjectAssetCache.Instance == null)
                {
                    Debug.LogWarning("[OptionButton] ProjectAssetCache.Instance became null while waiting for initialization.");
                    return;
                }

                var deferredTemplate = ProjectAssetCache.Instance.GetAsset<VisualTreeAsset>(BUTTON_TEMPLATE_PATH);
                
                if (deferredTemplate == null)
                {
                    Debug.LogWarning($"[OptionButton] Template '{BUTTON_TEMPLATE_PATH}' not found in ProjectAssetCache after initialization.");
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