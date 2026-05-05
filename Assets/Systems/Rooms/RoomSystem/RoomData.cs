using UnityEngine;

/// <summary>
/// ������ ������� (ScriptableObject)
/// �������� ����� Context Menu � Project Window
/// </summary>
[CreateAssetMenu(fileName = "NewRoom", menuName = "Room System/Room Data", order = 1)]
public class RoomData : ScriptableObject
{
    [Header("�������� ����������")]
    [Tooltip("���������� ������������� �������")]
    public string RoomId;

    [Tooltip("������������ �������� �������")]
    public string RoomName;

    [Header("���������� ��������")]
    [Tooltip("��� ������� (Sprite)")]
    public Sprite BackgroundSprite;

    [Tooltip("������ ������� ��� ����-�����")]
    public Sprite RoomIcon;

    [Header("��������")]
    [Tooltip("������ ��������� ��������� �� ���� �������")]
    public RoomTransitionData[] Transitions;

    [Header("���������")]
    [Tooltip("�������������� ������ ��� ����� � �������")]
    public AudioClip RoomMusic;

    [Tooltip("�������� ����� ������� ������� (���)")]
    public float EnterDelay = 0.5f;
}