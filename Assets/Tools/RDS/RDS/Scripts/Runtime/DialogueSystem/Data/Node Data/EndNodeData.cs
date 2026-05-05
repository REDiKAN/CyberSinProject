using System;

/// <summary>
/// ������ ��������� ����
/// </summary>
[Serializable]
public class EndNodeData : BaseNodeData
{
    public string NextDialogueName;
    public bool ShouldEndDialogue = true;
    public string DialogueEndName = "";
}