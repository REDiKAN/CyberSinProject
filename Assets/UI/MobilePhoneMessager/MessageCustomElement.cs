using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UIElements;

[UxmlElement]
public partial class MessageCustomElement : VisualElement
{
    private Label _messageLabel;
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
    
    public MessageCustomElement() { }
    
    public MessageCustomElement(VisualTreeAsset uxmlFile)
    {
        LoadTemplate(uxmlFile);
    }
    
    public void LoadTemplate(VisualTreeAsset uxmlFile)
    {
        // Очищаем предыдущее содержимое перед новым клонированием
        if (_isTemplateLoaded)
        {
            Clear();
            _messageLabel = null;
        }

        _uxmlFile = uxmlFile;
        _uxmlFile.CloneTree(this);
        
        _messageLabel = this.Q<Label>("MessageText");
        _isTemplateLoaded = true;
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
}
