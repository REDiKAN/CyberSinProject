using System;
using UnityEngine;

namespace DialogueSystem
{
    [Serializable]
    public class SpeechNovellNodeData : BaseNodeData
    {
        [TextArea] public string DialogueText;
        public string AudioClipGuid;
        public string SpeakerGuid;
        public string SpeakerName;
        public bool FocusOnSpeaker;
        public float HeightScale = 1f;
    }
}