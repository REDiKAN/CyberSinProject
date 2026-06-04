using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Messenger
{
    [UxmlElement]
    public partial class AvatarCustomElement : VisualElement
    {
        private VisualElement _avatarImage;
        private Sprite _cachedSprite;
        private VisualTreeAsset _uxmlFile;

        [UxmlAttribute("uxml-file")]
        public VisualTreeAsset UxmlFile
        {
            get => _uxmlFile;
            set
            {
                _uxmlFile = value;
                if (_uxmlFile != null)
                {
                    Clear();
                    _uxmlFile.CloneTree(this);
                    _avatarImage = this.Q<VisualElement>("Avatar");
                    UpdateAvatarImage();
                }
            }
        }

        public AvatarCustomElement() { }

        [UxmlAttribute]
        public Sprite AvatarSprite
        {
            get => _cachedSprite;
            set { _cachedSprite = value; UpdateAvatarImage(); }
        }

        private void UpdateAvatarImage()
        {
            // Ищем внутренний элемент, куда будем вешать фон
            if (_avatarImage == null) _avatarImage = this.Q<VisualElement>("Avatar");

            if (_avatarImage != null)
            {
                if (_cachedSprite != null)
                {
                    _avatarImage.style.backgroundImage = new StyleBackground(_cachedSprite);
                    _avatarImage.style.display = DisplayStyle.Flex;
                }
                else
                {
                    _avatarImage.style.backgroundImage = StyleKeyword.Null;
                    _avatarImage.style.display = DisplayStyle.None;
                }
        
                // ВАЖНО: Обнуляем фон на самом AvatarCustomElement, 
                // чтобы не было дублирования (большой картинки под маленькой)
                this.style.backgroundImage = StyleKeyword.Null;
                this.style.backgroundColor = Color.clear;
            }
        }
    }
}