using System;
using UnityEngine;

namespace DialogueSystem
{
    [Serializable]
    public class SubDialogueNodeData : BaseNodeData
    {
        [Tooltip("GUID контейнера диалога для запуска")]
        public string SubDialogueGuid = "";

        [Tooltip("Путь к контейнеру (для резервной загрузки)")]
        public string SubDialoguePath = "";
    }
}