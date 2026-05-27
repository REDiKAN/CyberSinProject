using System;
using UnityEngine;

namespace DialogueSystem
{
    public enum SpriteDisplayMode { Standard = 0, Solo = 1 }
    [Serializable]
    public class ShowSpriteInSlotNodeData : BaseNodeData
    {
        [Header("Display Mode")]
        public SpriteDisplayMode DisplayMode = SpriteDisplayMode.Standard;
        public string CharacterGuid = string.Empty;

        [Header("Slot & Sprite Settings")]
        [Range(0, 3)] public int SlotIndex = 0;
        public string SpriteAddress = string.Empty;
        public bool Flipped = false;

        [Header("Color Correction")]
        [Range(-180f, 180f)] public float Hue = 0f;
        [Range(-1f, 1f)] public float Saturation = 0f;
        [Range(-1f, 1f)] public float Brightness = 0f;
        [Range(0f, 1f)] public float HeightScale = 1f;
        public bool HasColorCorrection =>
            Mathf.Abs(Hue) > 0.01f || Mathf.Abs(Saturation) > 0.01f || Mathf.Abs(Brightness) > 0.01f;
    }
}