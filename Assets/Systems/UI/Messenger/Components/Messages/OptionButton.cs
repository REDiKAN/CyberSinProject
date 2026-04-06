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
            LoadTemplate(Resources.Load<VisualTreeAsset>(BUTTON_TEMPLATE_PATH));
            
            // Регистрируем обработчик клика
            this.RegisterCallback<ClickEvent>(HandleClick);
        }
        
        public OptionButton(VisualTreeAsset uxmlFile)
        {
            LoadTemplate(uxmlFile);
            this.RegisterCallback<ClickEvent>(HandleClick);
        }

        public virtual void LoadTemplate(VisualTreeAsset uxmlFile)
        {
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
        }

        [UxmlAttribute]     
        public string ButtonText
        {
            set 
            {
                _buttonText = value;
                if (_textLabel == null) return;
                _textLabel.text = value;
            }
            get 
            { 
                if (_textLabel == null) return string.Empty;
                return _textLabel.text;
            }
        }
    
        private string _buttonText;

        /// <summary>
        /// Обработчик клика по кнопке
        /// </summary>
        private void HandleClick(ClickEvent evt)
        {
            OnClick?.Invoke();
        }

        /// <summary>
        /// Добавляет класс для стилизации при наведении
        /// </summary>
        protected override void ExecuteDefaultActionAtTarget(EventBase evt)
        {
            base.ExecuteDefaultActionAtTarget(evt);

            if (evt is MouseEnterEvent)
            {
                AddToClassList("OptionButton:hover");
            }
            else if (evt is MouseLeaveEvent)
            {
                RemoveFromClassList("OptionButton:hover");
            }
        }
    }
}