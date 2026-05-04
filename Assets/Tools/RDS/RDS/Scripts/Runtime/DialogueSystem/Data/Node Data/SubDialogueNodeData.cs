using System;
using UnityEngine;

namespace DialogueSystem
{
    [Serializable]
    public class SubDialogueNodeData : BaseNodeData
    {
        [Tooltip("GUID ���������� ������� ��� �������")]
        public string SubDialogueGuid = "";

        [Tooltip("���� � ���������� (��� ��������� ��������)")]
        public string SubDialoguePath = "";
    }
}