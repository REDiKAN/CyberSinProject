using MobilePhoneMessager.Components;
using UnityEngine;
using UnityEngine.UIElements;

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
            Debug.LogWarning($"[MessageCustomElement] UXML template not found at path: {MESSAGE_TEMPLATE_PATH}");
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
                Debug.Log("[MessageCustomElement] Using Image element 'Avatar' directly (AvatarCustomElement not found)");
            }
        }
        
        _isTemplateLoaded = true;
    }

    private void TryLoadDefaultTemplate()
    {
        var template = ProjectAssetCache.Instance.GetAsset<VisualTreeAsset>(MESSAGE_TEMPLATE_PATH);
        if (template != null)
        {
            LoadTemplate(template);
            return;
        }

        RegisterDeferredTemplateLoad();
    }

    private void RegisterDeferredTemplateLoad()
    {
        void LoadWhenReady()
        {
            var deferredTemplate = ProjectAssetCache.Instance.GetAsset<VisualTreeAsset>(MESSAGE_TEMPLATE_PATH);
            if (deferredTemplate == null)
            {
                return;
            }

            ProjectAssetCache.Instance.Initialized -= LoadWhenReady;
            LoadTemplate(deferredTemplate);
        }

        ProjectAssetCache.Instance.Initialized -= LoadWhenReady;
        ProjectAssetCache.Instance.Initialized += LoadWhenReady;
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
