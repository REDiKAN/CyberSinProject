using UnityEngine.UIElements;

namespace Systems.UI.Messenger.Components.Messages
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