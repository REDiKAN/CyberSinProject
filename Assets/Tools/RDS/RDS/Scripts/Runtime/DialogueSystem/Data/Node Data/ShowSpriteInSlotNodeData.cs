using System;
using UnityEngine;

namespace DialogueSystem
{
    [Serializable]
    public class ShowSpriteInSlotNodeData : BaseNodeData
    {
        [Header("Sprite Settings")]
        [Tooltip("GUID спрайта для точной загрузки через AssetDatabase")]
        public string SpriteGuid = "";

        [Tooltip("Индекс слота (0-3): 0=SlotLeftFar, 1=SlotLeftNear, 2=SlotRightNear, 3=SlotRightFar")]
        [Range(0, 3)]
        public int SlotIndex = 0;

        [Header("Color Correction")]
        [Range(-180f, 180f)]
        public float Hue = 0f;

        [Range(-1f, 1f)]
        public float Saturation = 0f;

        [Range(-1f, 1f)]
        public float Brightness = 0f;

        /// <summary>
        /// Флаг оптимизации: проверяет, нужны ли вычисления коррекции
        /// </summary>
        public bool HasColorCorrection =>
            Mathf.Abs(Hue) > 0.01f ||
            Mathf.Abs(Saturation) > 0.01f ||
            Mathf.Abs(Brightness) > 0.01f;
    }
}