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

        // �������� ���������� ������ ��� ���������
        GameObject prefabToInstantiate = GetPrefabForMessage(message, messageType);
        if (prefabToInstantiate == null)
        {
            // ��������� �������: ���������� ����������� ��������� � �������
            if (!string.IsNullOrEmpty(message.Text))
            {
                base.AddMessage(message, MessageTypeDialogue.SpeechText);
            }
            return;
        }

        // ������� ��������� ���������
        GameObject messageGO = Instantiate(prefabToInstantiate, contentContainer);
        messageGO.transform.SetAsLastSibling();

        if (messageGO.TryGetComponent(out IMessageObject messageObject))
        {
            messageObject.InitializationContent(message);
            messageObject.SetCharacterAvatar(message.Sender);
            messageObject.SetCharacterName(message.Sender);
        }

        // ������������ � ���������� ���������
        ForceScrollToBottom();
    }

    private void ScrollToBottom()
    {
        // ������������� ��������� �����, ����� ���������, ��� ������� �������� ���������
        Canvas.ForceUpdateCanvases();

        // ������������� ������� ��������� � ����� ���
        if (scrollRect.content != null)
            scrollRect.verticalNormalizedPosition = 0f; // Unity ���������� 0 ��� "������ ����"
    }

    public void ForceScrollToBottom()
    {
        // ������������� ��������� �����, ����� ���������, ��� ������� �������� ���������
        Canvas.ForceUpdateCanvases();
        // ������������� ������� ��������� � ����� ���
        if (scrollRect.content != null)
            scrollRect.verticalNormalizedPosition = 0f; // Unity ���������� 0 ��� "������ ����"
    }
}
