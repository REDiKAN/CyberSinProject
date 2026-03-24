using System;
using UnityEngine;

namespace DialogueSystem
{
    /// <summary>
    /// Данные ноды ShowSpriteInSlot для сериализации.
    /// Хранит информацию о спрайте и слоте для отображения персонажа в новелле.
    /// </summary>
    [Serializable]
    public class ShowSpriteInSlotNodeData : BaseNodeData
    {
        [Tooltip("GUID спрайта для загрузки через AssetDatabase")]
        public string SpriteGuid = "";

        [Tooltip("Индекс слота (0-3): 0=SlotLeftFar, 1=SlotLeftNear, 2=SlotRightNear, 3=SlotRightFar")]
        public int SlotIndex = 0;
    }
}
