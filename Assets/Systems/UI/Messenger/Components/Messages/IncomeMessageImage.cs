using System.Threading.Tasks;
using CustomLogger;
using Systems.Core.Addressables;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Messenger.Components.Messages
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
                    CUL.LogWarning($"Failed to get ProjectAssetCache instance for template: {MESSAGE_TEMPLATE_PATH}");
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
                    CUL.LogWarning($"Template '{MESSAGE_TEMPLATE_PATH}' not found in ProjectAssetCache.");
                }
            }
            catch (System.Exception e)
            {
                CUL.LogError($"Error loading template: {e.Message}");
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
                CUL.LogWarning("Image element with name 'Image' not found in template");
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
