using UnityEngine.UIElements;

namespace UI.MobilePhoneMessager.Components.Messages
{
    [UxmlElement]
    public partial class IncomeMessageImage : MessageCustomElement
    {
        protected override string MESSAGE_TEMPLATE_PATH { get; } = "UI/IncomeMessageImage_UXML";
        
        public override void LoadTemplate(VisualTreeAsset uxmlFile)
        {
            base.LoadTemplate(uxmlFile);
            AddToClassList("IncomeMessage");
        }
        
        [UxmlAttribute]
        public string Image
        {
            set 
            {
                _messageText = value;
                if (_messageLabel == null) return;
                _messageLabel.text = value;
            }
            get 
            { 
                if (_messageLabel == null) return string.Empty;
                return _messageLabel.text;
            }
        }
        
        private string _image;
    }
}