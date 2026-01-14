using UnityEngine;

namespace UI.MobilePhoneMessager
{
    /// <summary>
    /// Конфигурационный объект для передачи данных сообщения.
    /// Обеспечивает расширяемость и унификацию API для всех типов сообщений.
    /// </summary>
    [System.Serializable]
    public class MessagePayload
    {
        /// <summary>
        /// Текст сообщения.
        /// </summary>
        public string Text;

        /// <summary>
        /// Имя отправителя. Если null — используется значение по умолчанию.
        /// </summary>
        public string SenderName;

        /// <summary>
        /// Спрайт аватарки. Если null — аватарка скрыта или используется значение по умолчанию.
        /// </summary>
        public Sprite Avatar;

        /// <summary>
        /// Конструктор для быстрого создания пэйлоада.
        /// </summary>
        /// <param name="text">Текст сообщения.</param>
        /// <param name="senderName">Имя отправителя (опционально).</param>
        /// <param name="avatar">Аватарка отправителя (опционально).</param>
        public MessagePayload(string text, string senderName = null, Sprite avatar = null)
        {
            Text = text;
            SenderName = senderName;
            Avatar = avatar;
        }

    }
}