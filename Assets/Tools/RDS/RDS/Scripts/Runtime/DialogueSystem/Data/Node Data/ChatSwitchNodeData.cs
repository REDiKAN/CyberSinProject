using System;
using UnityEngine;

[Serializable]
public class ChatSwitchNodeData : BaseNodeData
{
    [Tooltip("0 = Chat (Мессенджер), 1 = Novell (Визуальная новелла)")]
    public int TargetChatMode = 0;
}