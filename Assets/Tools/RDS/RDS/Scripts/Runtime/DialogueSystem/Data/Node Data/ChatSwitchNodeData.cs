using UnityEngine;
using UnityEngine.Serialization;

namespace DialogueSystem
{
    [System.Serializable]
    public class SwitchUIModeNodeData : BaseNodeData
    {
        [FormerlySerializedAs("TargetChatMode")]
        [Tooltip("0 = Messenger, 1 = VisualNovel")]
        public int TargetUIModeIndex = 0;
    }
}