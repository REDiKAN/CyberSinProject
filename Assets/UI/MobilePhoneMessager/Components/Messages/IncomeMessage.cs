using UnityEngine.UIElements;

namespace UI.MobilePhoneMessager.Components.Messages
{
    [UxmlElement]
    public partial class IncomeMessage : MessageCustomElement
    {
        protected override string MESSAGE_TEMPLATE_PATH { get; } = "UI/IncomeMessage_UXML";
        
        public override void LoadTemplate(VisualTreeAsset uxmlFile)
        {
            base.LoadTemplate(uxmlFile);
            AddToClassList("IncomeMessage");
        }
    }
}