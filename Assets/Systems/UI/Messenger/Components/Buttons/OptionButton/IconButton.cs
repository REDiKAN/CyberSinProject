using CustomLogger;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.MobilePhoneMessager.Components.Buttons
{
    /// <summary>
    /// Custom icon button element for Unity UI Toolkit.
    /// Supports VectorImage assignment in Unity Inspector.
    /// </summary>
    [UxmlElement]
    public partial class IconButton : VisualElement
    {
        private VisualTreeAsset _uxmlFile;
        private bool _isTemplateLoaded = false;
        private VectorImage _normalIcon;
        private VectorImage _hoverIcon;
        private string _eventPayload;
        
        /// <summary>
        /// UXML шаблон для загрузки.
        /// Можно перетащить файл в инспекторе Unity.
        /// </summary>
        [UxmlAttribute]
        public VisualTreeAsset UxmlFile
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
        
        /// <summary>
        /// Конструктор по умолчанию.
        /// </summary>
        public IconButton() 
        {
            if (_uxmlFile != null)
            {
                LoadTemplate(_uxmlFile);
            }
        }
        
        /// <summary>
        /// Конструктор с автоматической загрузкой шаблона.
        /// </summary>
        /// <param name="uxmlFile">UXML шаблон для загрузки.</param>
        public IconButton(VisualTreeAsset uxmlFile)
        {
            LoadTemplate(uxmlFile);
        }
        
        /// <summary>
        /// VectorImage для нормального состояния.
        /// Перетащите SVG файл в инспекторе Unity.
        /// </summary>
        [UxmlAttribute]
        public VectorImage NormalIcon
        {
            get => _normalIcon;
            set
            {
                _normalIcon = value;
                UpdateNormalImage();
            }
        }
        
        /// <summary>
        /// VectorImage для состояния hover.
        /// Перетащите SVG файл в инспекторе Unity.
        /// </summary>
        [UxmlAttribute]
        public VectorImage HoverIcon
        {
            get => _hoverIcon;
            set
            {
                _hoverIcon = value;
            }
        }
        
        /// <summary>
        /// Payload события при клике на кнопку.
        /// </summary>
        [UxmlAttribute]
        public string EventPayload
        {
            get => _eventPayload ?? string.Empty;
            set => _eventPayload = value;
        }
        
        /// <summary>
        /// Загружает UXML шаблон и инициализирует элементы.
        /// </summary>
        /// <param name="uxmlFile">UXML шаблон для загрузки.</param>
        public void LoadTemplate(VisualTreeAsset uxmlFile)
        {
            if (uxmlFile == null)
            {
                CUL.Warn("[IconButton] UXML file is null");
                return;
            }
            
            // Очищаем предыдущее содержимое
            if (_isTemplateLoaded)
            {
                UnregisterCallback<MouseEnterEvent>(OnMouseEnter);
                UnregisterCallback<MouseLeaveEvent>(OnMouseLeave);
                UnregisterCallback<ClickEvent>(OnClick);
                Clear();
            }
            
            uxmlFile.CloneTree(this);
            _isTemplateLoaded = true;
            
            // Применяем нормальное изображение
            UpdateNormalImage();
            
            // Регистрируем события
            RegisterCallback<MouseEnterEvent>(OnMouseEnter);
            RegisterCallback<MouseLeaveEvent>(OnMouseLeave);
            RegisterCallback<ClickEvent>(OnClick);
        }
        
        /// <summary>
        /// Применяет NormalIcon как фоновое изображение.
        /// </summary>
        private void UpdateNormalImage()
        {
            if (_normalIcon != null)
            {
                style.backgroundImage = new StyleBackground(_normalIcon);
            }
        }
        
        /// <summary>
        /// Обработчик события MouseEnter - переключает на hover иконку.
        /// </summary>
        private void OnMouseEnter(MouseEnterEvent evt)
        {
            if (_hoverIcon != null)
            {
                style.backgroundImage = new StyleBackground(_hoverIcon);
            }
        }
        
        /// <summary>
        /// Обработчик события MouseLeave - возвращает нормальную иконку.
        /// </summary>
        private void OnMouseLeave(MouseLeaveEvent evt)
        {
            UpdateNormalImage();
        }
        
        /// <summary>
        /// Обработчик события Click - генерирует событие с payload.
        /// </summary>
        private void OnClick(ClickEvent evt)
        {
            if (string.IsNullOrEmpty(_eventPayload))
            {
                Debug.LogWarning("[IconButton] Clicked but no EventPayload is set");
                return;
            }
            
            var buttonEvent = new IconButtonEvent
            {
                Payload = _eventPayload
            };
            
            SendEvent(buttonEvent);
        }
    }

    /// <summary>
    /// Custom event for icon button clicks.
    /// </summary>
    public class IconButtonEvent : EventBase<IconButtonEvent>
    {
        public string Payload { get; set; }

        public IconButtonEvent()
        {
            bubbles = true;
            tricklesDown = false;
        }
    }
}
