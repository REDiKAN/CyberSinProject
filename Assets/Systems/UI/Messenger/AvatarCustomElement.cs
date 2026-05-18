using CustomLogger;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Messenger.Components.Avatar
{
    /// <summary>
    /// Кастомный элемент для отображения аватарки.
    /// Упрощённая версия: не загружает UXML самостоятельно, принимает Sprite извне.
    /// Оставлен как UxmlElement для использования в UXML-инспекторе.
    /// </summary>
    [UxmlElement]
    public partial class AvatarCustomElement : VisualElement
    {
        private Image _avatarImage;
        private Sprite _cachedSprite;

        public AvatarCustomElement()
        {
            _avatarImage = new Image();
            _avatarImage.name = "Avatar";
            _avatarImage.style.flexGrow = 1;
            Add(_avatarImage);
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
        /// Очищает аватарку.
        /// </summary>
        public void ClearAvatar()
        {
            AvatarSprite = null;
        }

        /// <summary>
        /// Проверяет, установлена ли аватарка.
        /// </summary>
        public bool HasAvatar()
        {
            return _cachedSprite != null;
        }

        private void UpdateAvatarImage()
        {
            if (_avatarImage == null) return;

            _avatarImage.style.backgroundImage = _cachedSprite != null
                ? new StyleBackground(_cachedSprite)
                : new StyleBackground(StyleKeyword.Null);
            _avatarImage.visible = _cachedSprite != null;
        }
    }
}
