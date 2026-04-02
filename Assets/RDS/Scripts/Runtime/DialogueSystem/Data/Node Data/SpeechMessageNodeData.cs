using System;
using UnityEngine;

namespace DialogueSystem
{
    [Serializable]
    public class SpeechMessageNodeData : BaseNodeData
    {
        [TextArea] public string DialogueText;
        public string AudioClipGuid;
        public string SpeakerGuid;
        public string SpeakerName;
    }
}