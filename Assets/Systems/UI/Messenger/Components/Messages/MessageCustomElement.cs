using System.Threading.Tasks;
using CustomLogger;
using Systems.Core.Addressables;
using UnityEngine;
using UnityEngine.UIElements;
using AvatarCustomElement = Systems.UI.Messenger.Components.Avatar.AvatarCustomElement;

namespace Systems.UI.Messenger.Components.Messages
{
    [UxmlElement]
    public partial class MessageCustomElement : VisualElement
    {
        protected virtual string MESSAGE_TEMPLATE_PATH { get; } = "UI/IncomeMessage_UXML";
        private Label _messageLabel;
        private Label _nameLabel;
        private AvatarCustomElement _avatarElement;
        private VisualTreeAsset _uxmlFile;
        private bool _isTemplateLoaded = false;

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

        public MessageCustomElement()
        {
            TryLoadDefaultTemplate();
        }
    
        public virtual void LoadTemplate(VisualTreeAsset uxmlFile)
        {
            if (uxmlFile == null)
            {
                CUL.LogWarning($"UXML template not found at path: {MESSAGE_TEMPLATE_PATH}");
                return;
            }
        
            // Очищаем предыдущее содержимое перед новым клонированием
            if (_isTemplateLoaded)
            {
                Clear();
                _messageLabel = null;
                _nameLabel = null;
                _avatarElement = null;
            }

            _uxmlFile = uxmlFile;
            _uxmlFile.CloneTree(this);
        
            // Находим элементы по именам
            _messageLabel = this.Q<Label>("MessageText");
            _nameLabel = this.Q<Label>("Name");
            _avatarElement = this.Q<AvatarCustomElement>();
        
            // Если AvatarCustomElement не найден, пробуем найти Image
            if (_avatarElement == null)
            {
                var avatarImage = this.Q<Image>("Avatar");
                if (avatarImage != null)
                {
                    CUL.Log("Using Image element 'Avatar' directly (AvatarCustomElement not found)");
                }
            }
        
            _isTemplateLoaded = true;
        }

        private async void TryLoadDefaultTemplate()
        {
            // Ждем асинхронной инициализации кэша
            await LoadTemplateAsync();
        }

        private async Task LoadTemplateAsync()
        {
            try
            {
                // Ждем получения инстанса
                var cache = await ProjectAssetCache.GetInstanceAsync();
            
                if (cache == null)
                {
                    CUL.LogWarning($"Failed to get ProjectAssetCache instance for template: {MESSAGE_TEMPLATE_PATH}");
                    return;
                }
            
                // Ждем полной инициализации
                while (!cache.IsInitialized)
                {
                    await Task.Yield();
                }
            
                // Теперь загружаем шаблон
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

        [UxmlAttribute]     
        public string MessageText
        {
            set 
            {
                if (_messageLabel == null) return;
                _messageLabel.text = value;
            }
            get 
            { 
                if (_messageLabel == null) return string.Empty;
                return _messageLabel.text;
            }
        }
    
        [UxmlAttribute]
        public string Name
        {
            set
            {
                if (_nameLabel == null) return;
                _nameLabel.text = value;
            }
            get
            {
                if (_nameLabel == null) return string.Empty;
                return _nameLabel.text;
            }
        }
    
        [UxmlAttribute]
        public Sprite AvatarSprite
        {
            get
            {
                if (_avatarElement != null)
                {
                    return _avatarElement.AvatarSprite;
                }
            
                // Fallback: ищем Image элемент напрямую
                var avatarImage = this.Q<Image>("Avatar");
                if (avatarImage != null)
                {
                    return avatarImage.sprite;
                }
            
                return null;
            }
            set
            {
                if (_avatarElement != null)
                {
                    _avatarElement.AvatarSprite = value;
                    return;
                }
            
                // Fallback: устанавливаем напрямую в Image
                var avatarImage = this.Q<Image>("Avatar");
                if (avatarImage != null)
                {
                    avatarImage.sprite = value;
                    avatarImage.visible = value != null;
                }
            }
        }
    }
}
