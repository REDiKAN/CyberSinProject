using UnityEngine.UI;
using UnityEngine;

public class ChatMessengerPanel : ChatPanel
{
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private Transform contentContainer;

    public override void AddMessage(Message message, MessageTypeDialogue messageType)
    {
        if (contentContainer == null)
        {
            Debug.LogError("Content container not assigned in ChatPanel");
            return;
        }
        if (scrollRect == null)
        {
            Debug.LogError("ScrollRect not assigned in ChatPanel");
            return;
        }

        // Получаем правильный префаб для сообщения
        GameObject prefabToInstantiate = GetPrefabForMessage(message, messageType);
        if (prefabToInstantiate == null)
        {
            // Резервный вариант: используем стандартное сообщение с текстом
            if (!string.IsNullOrEmpty(message.Text))
            {
                base.AddMessage(message, MessageTypeDialogue.SpeechText);
            }
            return;
        }

        // Создаем экземпляр сообщения
        GameObject messageGO = Instantiate(prefabToInstantiate, contentContainer);
        messageGO.transform.SetAsLastSibling();

        if (messageGO.TryGetComponent(out IMessageObject messageObject))
        {
            messageObject.InitializationContent(message);
            messageObject.SetCharacterAvatar(message.Sender);
            messageObject.SetCharacterName(message.Sender);
        }

        // Прокручиваем к последнему сообщению
        ForceScrollToBottom();
    }

    private void ScrollToBottom()
    {
        // Принудительно обновляем холст, чтобы убедиться, что размеры контента актуальны
        Canvas.ForceUpdateCanvases();

        // Устанавливаем позицию прокрутки в самый низ
        if (scrollRect.content != null)
            scrollRect.verticalNormalizedPosition = 0f; // Unity использует 0 для "самого низа"
    }

    public void ForceScrollToBottom()
    {
        // Принудительно обновляем холст, чтобы убедиться, что размеры контента актуальны
        Canvas.ForceUpdateCanvases();
        // Устанавливаем позицию прокрутки в самый низ
        if (scrollRect.content != null)
            scrollRect.verticalNormalizedPosition = 0f; // Unity использует 0 для "самого низа"
    }
}
