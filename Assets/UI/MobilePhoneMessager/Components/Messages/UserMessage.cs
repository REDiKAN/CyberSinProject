using UnityEngine.UIElements;

namespace UI.MobilePhoneMessager.Components.Messages
{
    [UxmlElement]
    public partial class UserMessage : MessageCustomElement
    {
        protected override string MESSAGE_TEMPLATE_PATH { get; } = "UI/UserMessage_UXML";
        public override void LoadTemplate(VisualTreeAsset uxmlFile)
        {
            base.LoadTemplate(uxmlFile);
            AddToClassList("UserMessage");
        }
    }
}