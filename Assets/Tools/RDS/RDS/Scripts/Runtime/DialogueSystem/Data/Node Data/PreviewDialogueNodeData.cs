using System;
using UnityEngine;

namespace DialogueSystem
{
    /// <summary>
    /// Данные для узла PreviewDialogueNode.
    /// Содержит только позицию и GUID, так как контент узла динамически подтягивается из связанных нод.
    /// </summary>
    [Serializable]
    public class PreviewDialogueNodeData : BaseNodeData
    {
        // Специфические данные не требуются
    }
}