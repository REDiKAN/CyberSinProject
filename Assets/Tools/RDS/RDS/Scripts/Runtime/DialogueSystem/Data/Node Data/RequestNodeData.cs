using System;

namespace DialogueSystem
{
    /// <summary>
    /// Режим продвижения диалога после выполнения RequestNode.
    /// </summary>
    public enum DialogueAdvanceMode { Auto, Manual, Toggle }

    /// <summary>
    /// Data-класс для сериализации узла Request в DialogueContainer.
    /// </summary>
    [Serializable]
    public class RequestNodeData : BaseNodeData 
    { public DialogueAdvanceMode AdvanceMode = DialogueAdvanceMode.Manual; }
}