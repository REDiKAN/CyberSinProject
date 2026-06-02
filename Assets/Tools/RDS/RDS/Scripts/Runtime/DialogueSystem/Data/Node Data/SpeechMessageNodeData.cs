using UnityEngine;

namespace DialogueSystem
{
    [System.Serializable]
    public class SpeechMessageNodeData : BaseNodeData
    {
        [TextArea] public string DialogueText;
        public string AudioClipGuid;
        public string SpeakerGuid;
        public string SpeakerName;
        public string SelectedAvatarName = string.Empty;
    }
}