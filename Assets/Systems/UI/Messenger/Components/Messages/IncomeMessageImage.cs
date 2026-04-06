using UnityEngine;
using UnityEngine.UIElements;

namespace UI.MobilePhoneMessager.Components.Messages
{
    [UxmlElement]
    public partial class IncomeMessageImage : MessageCustomElement
    {
        protected override string MESSAGE_TEMPLATE_PATH { get; } = "UI/IncomeMessageImage_UXML";
        
        /// <summary>
        /// Конструктор по умолчанию.
        /// </summary>
        public IncomeMessageImage()
        {
            // Загружаем правильный шаблон напрямую, т.к. базовый конструктор
            // вызывается до инициализации MESSAGE_TEMPLATE_PATH
            var template = ProjectAssetCache.Instance.GetAsset<VisualTreeAsset>(MESSAGE_TEMPLATE_PATH);
            if (template != null)
            {
                LoadTemplate(template);
            }
        }
        
        public override void LoadTemplate(VisualTreeAsset uxmlFile)
        {
            base.LoadTemplate(uxmlFile);
            AddToClassList("IncomeMessage");
            
            // Находим Image элемент по имени
            _imageElement = this.Q<Image>("Image");
            
            if (_imageElement == null)
            {
                Debug.LogWarning("[IncomeMessageImage] Image element with name 'Image' not found in template");
            }
            
            // Применяем текущее изображение
            UpdateImage();
        }
        
        [UxmlAttribute]
        public Sprite Image
        {
            get => _cachedImage;
            set
            {
                _cachedImage = value;
                UpdateImage();
            }
        }
        
        private Sprite _cachedImage;
        private Image _imageElement;
        
        /// <summary>
        /// Обновляет изображение в Image элементе.
        /// </summary>
        private void UpdateImage()
        {
            if (_imageElement == null)
            {
                return;
            }
            
            _imageElement.sprite = _cachedImage;
            _imageElement.visible = _cachedImage != null;
        }
    }
}
