using UnityEngine;

/// <summary>
/// ������ ������ ��� ��������� � ����
/// </summary>
[System.Serializable]
public class Message
{
    /// <summary>
    /// ��� ���������: NPC, ����� ��� ���������
    /// </summary>
    public SenderType Type;

    /// <summary>
    /// ����� ��������� (��� ��������� ���������)
    /// </summary>
    public string Text;

    /// <summary>
    /// ����������� ��� ��������� (������)
    /// </summary>
    public Sprite Image;

    /// <summary>
    /// ����� ��� ��������� ( AudioClip )
    /// </summary>
    public AudioClip Audio;

    /// <summary>
    /// ��������, ����������� ��������� (��� NPC)
    /// </summary>
    public CharacterData Sender;
}

/// <summary>
/// ���� ��������� � ����
/// </summary>
public enum SenderType
{
    NPC,      // ��������� �� NPC
    Player,   // ��������� �� ������
    System    // ��������� ��������� (��������, "������ ��������")
}

public enum MessageTypeDialogue
{
    System,
    Speech, SpeechText, SpeechImage, SpeechAudio,
    OptionText, OptionImage, OptionAudio,
    Event, Log
}

