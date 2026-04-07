using UnityEngine;

namespace Systems.ResourceLoading.Models
{
    /// <summary>
    /// Модель данных для персонажа в новелл-режиме.
    /// Содержит всю информацию, необходимую для отображения.
    /// </summary>
    public class CharacterVisualData
    {
        public string CharacterName { get; set; }
        public Sprite Sprite { get; set; }
        public int SlotIndex { get; set; }
        public string Pose { get; set; }

        public CharacterVisualData(string name, Sprite sprite, int slotIndex, string pose = "normal")
        {
            CharacterName = name;
            Sprite = sprite;
            SlotIndex = slotIndex;
            Pose = pose;
        }
    }

    /// <summary>
    /// Модель данных для фона в новелл-режиме.
    /// </summary>
    public class BackgroundVisualData
    {
        public Sprite BackgroundSprite { get; set; }
        public string BackgroundId { get; set; }

        public BackgroundVisualData(Sprite sprite, string id)
        {
            BackgroundSprite = sprite;
            BackgroundId = id;
        }
    }

    /// <summary>
    /// Модель состояния экрана новеллы.
    /// Содержит всё состояние для отображения: фон, персонажи, текст.
    /// </summary>
    public class NovelScreenState
    {
        public BackgroundVisualData Background { get; set; }
        public CharacterVisualData[] Characters { get; set; }
        public string CurrentText { get; set; }
        public string SpeakerName { get; set; }

        public NovelScreenState()
        {
            Characters = new CharacterVisualData[0];
        }
    }

    /// <summary>
    /// Модель данных для сообщения в чат-режиме.
    /// </summary>
    public class ChatMessageData
    {
        public string Text { get; set; }
        public string SenderName { get; set; }
        public Sprite Avatar { get; set; }
        public Sprite Image { get; set; }
        public bool IsUserMessage { get; set; }
        public int DelayMs { get; set; }

        public ChatMessageData(
            string text,
            string senderName,
            Sprite avatar = null,
            Sprite image = null,
            bool isUser = false,
            int delayMs = 1000)
        {
            Text = text;
            SenderName = senderName;
            Avatar = avatar;
            Image = image;
            IsUserMessage = isUser;
            DelayMs = delayMs;
        }
    }

    /// <summary>
    /// Модель состояния экрана чата.
    /// </summary>
    public class ChatScreenState
    {
        public ChatMessageData[] Messages { get; set; }
        public string[] AvailableOptions { get; set; }
        public bool IsWaitingForInput { get; set; }

        public ChatScreenState()
        {
            Messages = new ChatMessageData[0];
            AvailableOptions = new string[0];
        }
    }
}
