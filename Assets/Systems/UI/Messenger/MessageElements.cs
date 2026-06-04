using CustomLogger;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Messenger
{
    /// <summary>
    /// Базовый элемент сообщения. Заменяет MessageCustomElement.
    /// Не является UxmlElement — создаётся программно через фабрику.
    /// </summary>
    public class MessageElement : VisualElement
    {
        protected Label _messageLabel;
        protected Label _nameLabel;
        protected VisualElement _avatarElement;
        protected bool _isTemplateLoaded = false;

        public MessageElement(VisualTreeAsset template)
        {
            if (template == null)
            {
                CUL.LogWarning("[MessageElement] Template is null, creating fallback UI");
                CreateFallbackUI();
                return;
            }

            template.CloneTree(this);
            _messageLabel = this.Q<Label>("MessageText");
            _nameLabel = this.Q<Label>("Name");
            _avatarElement = this.Q<AvatarCustomElement>();
            if (_avatarElement == null)
                _avatarElement = this.Q("Avatar");
            _isTemplateLoaded = true;
        }

        private void CreateFallbackUI()
        {
            style.flexDirection = FlexDirection.Row;
            style.paddingTop = 8;
            style.paddingBottom = 8;
            style.paddingLeft = 12;
            style.paddingRight = 12;

            _nameLabel = new Label("Unknown");
            _nameLabel.style.color = new StyleColor(Color.gray);
            _nameLabel.style.fontSize = 12;
            Add(_nameLabel);

            _messageLabel = new Label("Message");
            _messageLabel.style.color = new StyleColor(Color.white);
            _messageLabel.style.flexGrow = 1;
            _messageLabel.style.whiteSpace = WhiteSpace.Normal;
            Add(_messageLabel);

            _isTemplateLoaded = true;
        }

        public string MessageText
        {
            get => _messageLabel?.text ?? string.Empty;
            set { if (_messageLabel != null) _messageLabel.text = value ?? string.Empty; }
        }

        public string SenderName
        {
            get => _nameLabel?.text ?? string.Empty;
            set { if (_nameLabel != null) _nameLabel.text = value ?? string.Empty; }
        }

        public Sprite AvatarSprite
        {
            set
            {
                if (_avatarElement is AvatarCustomElement custom)
                {
                    custom.AvatarSprite = value;
                }
                else if (_avatarElement is Image img)
                {
                    img.sprite = value;
                }
                else if (_avatarElement != null)
                {
                    _avatarElement.style.backgroundImage = value != null 
                        ? new StyleBackground(value) 
                        : new StyleBackground(StyleKeyword.Null);
                }
            }
        }
    }

    /// <summary>
    /// Входящее текстовое сообщение.
    /// </summary>
    public class IncomeMessageElement : MessageElement
    {
        public IncomeMessageElement(VisualTreeAsset template, string text, string senderName, Sprite avatar)
            : base(template)
        {
            AddToClassList("IncomeMessage");
            MessageText = text;
            SenderName = senderName;
            AvatarSprite = avatar;
        }
    }

    /// <summary>
    /// Входящее сообщение с изображением.
    /// </summary>
    public class IncomeMessageImageElement : MessageElement
    {
        private Image _imageElement;
        private Sprite _cachedImage;

        public IncomeMessageImageElement(VisualTreeAsset template, Sprite image, string senderName, Sprite avatar)
            : base(template)
        {
            AddToClassList("IncomeMessage");
            SenderName = senderName;
            AvatarSprite = avatar;

            // Find image element after base template loading
            _imageElement = this.Q<Image>("Image");
            if (_imageElement == null)
            {
                CUL.LogWarning("[IncomeMessageImageElement] Image element with name 'Image' not found in template");
            }

            Image = image;
        }

        public Sprite Image
        {
            get => _cachedImage;
            set
            {
                _cachedImage = value;
                UpdateImage();
            }
        }

        private void UpdateImage()
        {
            if (_imageElement == null) return;
            _imageElement.sprite = _cachedImage;
            _imageElement.visible = _cachedImage != null;
        }
    }

    /// <summary>
    /// Сообщение пользователя.
    /// </summary>
    public class UserMessageElement : MessageElement
    {
        public UserMessageElement(VisualTreeAsset template, string text, string senderName, Sprite avatar)
            : base(template)
        {
            AddToClassList("UserMessage");
            MessageText = text;
            SenderName = senderName;
            AvatarSprite = avatar;
        }
    }

    /// <summary>
    /// Кнопка опции (ответа). Заменяет OptionButton.
    /// </summary>
    public class OptionButtonElement : VisualElement
    {
        private Label _textLabel;
        private System.Action _onClick;

        public OptionButtonElement(VisualTreeAsset template, string buttonText, System.Action onClick)
        {
            _onClick = onClick;

            if (template != null)
            {
                template.CloneTree(this);
                _textLabel = this.Q<Label>("Text");
            }
            else
            {
                CreateFallbackUI();
            }

            ButtonText = buttonText;
            AddToClassList("OptionButtonStyle");

            // Регистрируем клик на сам элемент
            RegisterCallback<ClickEvent>(HandleClick);
        }

        private void CreateFallbackUI()
        {
            var background = new VisualElement
            {
                style = {
                    backgroundColor = new StyleColor(new Color(0.2f, 0.2f, 0.2f, 0.8f)),
                    paddingTop = 10,
                    paddingBottom = 10,
                    paddingLeft = 20,
                    paddingRight = 20,
                    flexGrow = 1,
                    justifyContent = Justify.Center,
                    alignItems = Align.Center
                }
            };

            _textLabel = new Label("Fallback Text")
            {
                style = {
                    color = new StyleColor(Color.white),
                    unityTextAlign = TextAnchor.MiddleCenter,
                    flexGrow = 1
                }
            };

            background.Add(_textLabel);
            Add(background);
        }

        public string ButtonText
        {
            get => _textLabel?.text ?? string.Empty;
            set { if (_textLabel != null) _textLabel.text = value ?? string.Empty; }
        }

        private void HandleClick(ClickEvent evt)
        {
            _onClick?.Invoke();
        }
    }
}
