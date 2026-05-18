using UnityEngine;

namespace Systems.UI.Messenger
{
    /// <summary>
    /// Конфигурационный объект для передачи данных сообщения.
    /// Упрощённая версия: используется только внутри ChatMessageManager.
    /// </summary>
    [System.Serializable]
    public class MessagePayload
    {
        public string Text;
        public string SenderName;
        public Sprite Avatar;

        public MessagePayload(string text, string senderName = null, Sprite avatar = null)
        {
            Text = text;
            SenderName = senderName;
            Avatar = avatar;
        }
    }

    /// <summary>
    /// Пэйлоад для сообщения с изображением.
    /// </summary>
    [System.Serializable]
    public class ImageMessagePayload : MessagePayload
    {
        public Sprite Image;

        public ImageMessagePayload(string senderName = null, Sprite avatar = null, Sprite image = null)
            : base(null, senderName, avatar)
        {
            Image = image;
        }
    }
}
