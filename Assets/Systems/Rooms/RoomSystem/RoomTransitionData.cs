using UnityEngine;
using System;

/// <summary>
/// ������ �������� ����� ���������
/// </summary>
[Serializable]
public class RoomTransitionData
{
    [Tooltip("ID �������, � ������� ���� �������")]
    public string TargetRoomId;

    [Tooltip("�������� ������ � UXML (��������: Btn_Door_1)")]
    public string ButtonName;

    [Tooltip("����� �� ������ (�����������)")]
    public string ButtonText;

    [Tooltip("��������� �� ����/������� ��� ��������")]
    public bool RequiresItem;

    [Tooltip("ID ���������� ��������")]
    public string RequiredItemId;

    [Tooltip("��������� ���� ������� �����������")]
    public string LockedMessage = "�������";
}