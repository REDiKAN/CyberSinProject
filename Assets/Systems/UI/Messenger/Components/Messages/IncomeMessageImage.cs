using System.Threading.Tasks;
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
            // Загружаем правильный шаблон асинхронно, т.к. базовый конструктор
            // вызывается до инициализации MESSAGE_TEMPLATE_PATH
            _ = LoadTemplateAsync();
        }

        private async Task LoadTemplateAsync()
        {
            try
            {
                var cache = await ProjectAssetCache.GetInstanceAsync();
                
                if (cache == null)
                {
                    Debug.LogWarning($"[IncomeMessageImage] Failed to get ProjectAssetCache instance for template: {MESSAGE_TEMPLATE_PATH}");
                    return;
                }
                
                while (!cache.IsInitialized)
                {
                    await Task.Yield();
                }
                
                var template = cache.GetAsset<VisualTreeAsset>(MESSAGE_TEMPLATE_PATH);
                if (template != null)
                {
                    LoadTemplate(template);
                }
                else
                {
                    Debug.LogWarning($"[IncomeMessageImage] Template '{MESSAGE_TEMPLATE_PATH}' not found in ProjectAssetCache.");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[IncomeMessageImage] Error loading template: {e.Message}");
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
