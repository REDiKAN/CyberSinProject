// Assets/Scripts/SpeechImageMessage.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Компонент для отображения сообщения в виде изображения от персонажа
/// Реализует интерфейс IMessageObject для интеграции с ChatPanel
/// </summary>
public class SpeechImageMessage : MonoBehaviour, IMessageObject
{
    [Header("Character Data")]
    [SerializeField] private Image characterAvatar;
    [SerializeField] private TMP_Text characterName;

    [Header("Message Data")]
    [SerializeField] private Image messageImage;

    [SerializeField] private GameObject noImagePlaceholder; // Объект-заполнитель для случая отсутствия изображения


    private void Awake()
    {
        // Инициализация объекта-заполнителя, если он не назначен
        if (noImagePlaceholder == null)
        {
            noImagePlaceholder = new GameObject("NoImagePlaceholder");
            noImagePlaceholder.transform.SetParent(transform);
            noImagePlaceholder.SetActive(false);

            // Создаем текстовый компонент для отображения ошибки
            var textObj = new GameObject("ErrorText");
            textObj.transform.SetParent(noImagePlaceholder.transform);
            var text = textObj.AddComponent<TMP_Text>();
            text.text = "Изображение отсутствует";
            text.color = Color.red;
            text.fontSize = 14;
        }
    }

    public void InitializationContent(Message contentMessage)
    {
        if (messageImage == null)
        {
            Debug.LogError("messageImage is not assigned!");

            // Показываем заполнитель
            if (noImagePlaceholder != null)
                noImagePlaceholder.SetActive(true);

            return;
        }

        // Скрываем заполнитель
        if (noImagePlaceholder != null)
            noImagePlaceholder.SetActive(false);

        if (contentMessage.Image != null)
        {
            messageImage.sprite = contentMessage.Image;
            messageImage.enabled = true;
        }
        else
        {
            messageImage.enabled = false;
            Debug.LogWarning("Попытка отобразить сообщение без изображения");

            // Показываем заполнитель
            if (noImagePlaceholder != null)
                noImagePlaceholder.SetActive(true);
        }

        SetCharacterAvatar(contentMessage.Sender);
        SetCharacterName(contentMessage.Sender);
    }

    public void SetCharacterAvatar(CharacterData character)
    {
        if (characterAvatar != null && character != null && character.Icon != null)
            characterAvatar.sprite = character.Icon;
    }

    public void SetCharacterName(CharacterData character)
    {
        if (characterName != null && character != null)
        {
            characterName.text = character.FirstName;
            characterName.color = character.NameColor;
        }
    }
}