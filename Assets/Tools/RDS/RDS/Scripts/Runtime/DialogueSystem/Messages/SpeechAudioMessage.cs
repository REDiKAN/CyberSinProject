// Assets/Scripts/SpeechAudioMessage.cs
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// ������ ��������� � ����� �� ��������� (��� ������/�����������)
/// </summary>
public class SpeechAudioMessage : MonoBehaviour, IMessageObject
{
    [Header("Character Data")]
    [SerializeField] private Image characterAvatar;
    [SerializeField] private TMP_Text characterName;

    [Header("Message Data")]
    // ����� �� ������������ ���������, �� ����� �������������� ��� �������� ���������������
    // ���������� ������� ����� ���� ������ ��� ��������� ������ �������� � �.�.
    [SerializeField] private GameObject audioIndicator; // �����������

    public void InitializationContent(Message contentMessage)
    {
        // ����� �������������� � DialogueManager, ����� ������ ������
        if (audioIndicator != null)
        {
            audioIndicator.SetActive(contentMessage.Audio != null);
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
