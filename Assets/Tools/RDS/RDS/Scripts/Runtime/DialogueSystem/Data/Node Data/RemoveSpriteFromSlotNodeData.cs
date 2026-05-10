using System;
using UnityEngine;

namespace DialogueSystem
{
    public enum RemoveSpriteMode { SpecificSlot = 0, SoloSlot = 1, AllSlots = 2 }

    [Serializable]
    public class RemoveSpriteFromSlotNodeData : BaseNodeData
    {
        public RemoveSpriteMode RemoveMode = RemoveSpriteMode.SpecificSlot;
        [Range(0, 3)] public int SlotIndex = 0;
    }
}