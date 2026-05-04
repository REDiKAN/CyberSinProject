using CustomLogger;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Messenger.Components.Avatar
{
    /// <summary>
    /// Кастомный элемент для отображения аватарки.
    /// </summary>
    [UxmlElement]
    public partial class AvatarCustomElement : VisualElement
    {
#pragma warning disable CS0618
        public new class UxmlFactory : UxmlFactory<AvatarCustomElement, UxmlTraits> { }

        public new class UxmlTraits : VisualElement.UxmlTraits
        {
            private readonly UxmlAssetAttributeDescription<VisualTreeAsset> _uxmlFileAttribute =
                new UxmlAssetAttributeDescription<VisualTreeAsset> { name = "uxml-file" };

            private readonly UxmlAssetAttributeDescription<Sprite> _avatarSpriteAttribute =
                new UxmlAssetAttributeDescription<Sprite> { name = "avatar-sprite" };

            public override void Init(VisualElement ve, IUxmlAttributes bag, CreationContext cc)
            {
                base.Init(ve, bag, cc);

                var element = (AvatarCustomElement)ve;
                element.uxmlFile = _uxmlFileAttribute.GetValueFromBag(bag, cc);
                element.AvatarSprite = _avatarSpriteAttribute.GetValueFromBag(bag, cc);
            }
        }
#pragma warning restore CS0618

        private VisualTreeAsset _uxmlFile;
        private Image _avatarImage;
        private bool _isTemplateLoaded = false;
        private Sprite _cachedSprite;
        
        /// <summary>
        /// UXML шаблон для загрузки.
        /// Можно перетащить файл в инспекторе Unity.
        /// </summary>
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
        
        /// <summary>
        /// Конструктор по умолчанию.
        /// </summary>
        public AvatarCustomElement() { }
        
        /// <summary>
        /// Конструктор с автоматической загрузкой шаблона.
        /// </summary>
        /// <param name="uxmlFile">UXML шаблон для загрузки.</param>
        public AvatarCustomElement(VisualTreeAsset uxmlFile)
        {
            LoadTemplate(uxmlFile);
        }
        
        /// <summary>
        /// Sprite аватарки. Установи из кода или через инспектор.
        /// Если null — аватарка не отображается.
        /// </summary>
        [UxmlAttribute]
        public Sprite AvatarSprite
        {
            get => _cachedSprite;
            set
            {
                _cachedSprite = value;
                UpdateAvatarImage();
            }
        }
        
        /// <summary>
        /// Загружает UXML шаблон и инициализирует элементы.
        /// </summary>
        /// <param name="uxmlFile">UXML шаблон для загрузки.</param>
        public void LoadTemplate(VisualTreeAsset uxmlFile)
        {
            if (uxmlFile == null)
            {
                CUL.LogWarning("[AvatarCustomElement] UXML file is null");
                return;
            }
            
            // Очищаем предыдущее содержимое
            if (_isTemplateLoaded)
            {
                Clear();
                _avatarImage = null;
            }
            
            uxmlFile.CloneTree(this);
            
            // Находим Image элемент по имени
            _avatarImage = this.Q<Image>("Avatar");
            
            if (_avatarImage == null)
            {
                CUL.LogWarning("[AvatarCustomElement] Image element with name 'Avatar' not found in template");
            }
            
            _isTemplateLoaded = true;
            
            // Применяем текущий спрайт
            UpdateAvatarImage();
        }
        
        /// <summary>
        /// Очищает аватарку.
        /// </summary>
        public void ClearAvatar()
        {
            AvatarSprite = null;
        }
        
        /// <summary>
        /// Проверяет, установлена ли аватарка.
        /// </summary>
        /// <returns>True если аватарка установлена.</returns>
        public bool HasAvatar()
        {
            return _cachedSprite != null;
        }
        
        /// <summary>
        /// Обновляет изображение в Image элементе.
        /// </summary>
        private void UpdateAvatarImage()
        {
            if (_avatarImage == null)
            {
                return;
            }
            
            _avatarImage.style.backgroundImage = _cachedSprite != null 
                ? new StyleBackground(_cachedSprite) 
                : new StyleBackground(StyleKeyword.Null);
            _avatarImage.visible = _cachedSprite != null;
        }
    }
}
