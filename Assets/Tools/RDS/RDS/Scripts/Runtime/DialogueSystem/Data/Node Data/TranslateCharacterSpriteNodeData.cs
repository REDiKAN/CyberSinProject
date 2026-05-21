using System;
using UnityEngine;

namespace DialogueSystem
{
    public enum TranslateMode { Absolute, Relative }

    [Serializable]
    public class TranslateCharacterSpriteNodeData : BaseNodeData
    {
        [Header("Target")]
        [Range(0, 3)] public int SlotIndex = 0;
        public TranslateMode Mode = TranslateMode.Absolute;

        [Header("Parameters")]
        [Range(-1.0f, 1.0f)] public float Offset = 0.0f;
        [Min(0.0f)] public float Duration = 0.5f;
    }
}