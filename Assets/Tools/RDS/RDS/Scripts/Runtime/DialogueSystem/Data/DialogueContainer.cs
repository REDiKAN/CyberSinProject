using DialogueSystem;
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class DialogueContainer : ScriptableObject
{
    [Header("Entry Node")]
    public EntryNodeData EntryNodeData;
    [Header("Node Connections")]
    public List<NodeLinkData> NodeLinks = new List<NodeLinkData>();
    [Header("Speech Nodes")]
    public List<SpeechNodeData> SpeechNodeDatas = new List<SpeechNodeData>();
    [Header("Option Nodes")]
    public List<OptionNodeData> OptionNodeDatas = new List<OptionNodeData>();
    [Header("Exposed Properties")]
    public List<ExposedProperty> ExposedProperties = new List<ExposedProperty>();
    public List<IntExposedProperty> IntExposedProperties = new List<IntExposedProperty>();
    public List<StringExposedProperty> StringExposedProperties = new List<StringExposedProperty>();
    [Header("Condition Nodes")]
    public List<IntConditionNodeData> IntConditionNodeDatas = new List<IntConditionNodeData>();
    public List<StringConditionNodeData> StringConditionNodeDatas = new List<StringConditionNodeData>();
    [Header("Modify Int Nodes")]
    public List<ModifyIntNodeData> ModifyIntNodeDatas = new List<ModifyIntNodeData>();
    [Header("End Nodes")]
    public List<EndNodeData> EndNodeDatas = new List<EndNodeData>();
    [Header("Speech Image Nodes")]
    public List<SpeechNodeImageData> SpeechNodeImageDatas = new List<SpeechNodeImageData>();
    [Header("Option Image Nodes")]
    public List<OptionNodeImageData> OptionNodeImageDatas = new List<OptionNodeImageData>();
    [Header("Base Character")]
    public string BaseCharacterGuid;
    [Header("Event Nodes")]
    public List<EventNodeData> EventNodeDatas = new List<EventNodeData>();
    [Header("Character Condition Nodes")]
    public List<CharacterIntConditionNodeData> CharacterIntConditionNodeDatas = new List<CharacterIntConditionNodeData>();
    [Header("Character Modify Int Nodes")]
    public List<CharacterModifyIntNodeData> CharacterModifyIntNodeDatas = new List<CharacterModifyIntNodeData>();
    [Header("Debug Nodes")]
    public List<DebugLogNodeData> DebugLogNodeDatas = new List<DebugLogNodeData>();
    public List<DebugWarningNodeData> DebugWarningNodeDatas = new List<DebugWarningNodeData>();
    public List<DebugErrorNodeData> DebugErrorNodeDatas = new List<DebugErrorNodeData>();
    [Header("Speech Rand Nodes")]
    public List<SpeechRandNodeData> SpeechRandNodeDatas = new List<SpeechRandNodeData>();
    public List<RandomBranchNodeData> RandomBranchNodeDatas = new List<RandomBranchNodeData>();
    [SerializeField] private List<NoteNodeData> noteNodeDatas = new List<NoteNodeData>();
    public List<NoteNodeData> NoteNodeDatas => noteNodeDatas;
    [Header("Timer Nodes")]
    public List<TimerNodeData> TimerNodeDatas = new List<TimerNodeData>();
    [Header("Pause Nodes")]
    public List<PauseNodeData> PauseNodeDatas = new List<PauseNodeData>();
    [Header("Wire Nodes")]
    public List<WireNodeData> WireNodeDatas = new List<WireNodeData>();
    [Header("Character Button Press Nodes")]
    public List<CharacterButtonPressNodeData> CharacterButtonPressNodeDatas = new List<CharacterButtonPressNodeData>();
    [Header("Switch UI Mode Nodes")]
    public List<SwitchUIModeNodeData> SwitchUIModeNodeDatas = new List<SwitchUIModeNodeData>();
    [Header("Sub Dialogue Nodes")]
    public List<SubDialogueNodeData> SubDialogueNodeDatas = new List<SubDialogueNodeData>();
    [Header("Show Sprite In Slot Nodes")]
    public List<ShowSpriteInSlotNodeData> ShowSpriteInSlotNodeDatas = new List<ShowSpriteInSlotNodeData>();
    [Header("Set Background Nodes")]
    public List<SetBackgroundNodeData> SetBackgroundNodeDatas = new List<SetBackgroundNodeData>();
    [Header("Clear Background Nodes")]
    public List<ClearBackgroundNodeData> ClearBackgroundNodeDatas = new List<ClearBackgroundNodeData>();
    [Header("Character String Nodes")]
    public List<CharacterStringConditionNodeData> CharacterStringConditionNodeDatas = new List<CharacterStringConditionNodeData>();
    public List<CharacterModifyStringNodeData> CharacterModifyStringNodeDatas = new List<CharacterModifyStringNodeData>();
    [Header("Character Float Nodes")]
    public List<CharacterFloatConditionNodeData> CharacterFloatConditionNodeDatas = new List<CharacterFloatConditionNodeData>();
    public List<CharacterModifyFloatNodeData> CharacterModifyFloatNodeDatas = new List<CharacterModifyFloatNodeData>();
    [Header("Character Bool Nodes")]
    public List<CharacterBoolConditionNodeData> CharacterBoolConditionNodeDatas = new List<CharacterBoolConditionNodeData>();
    public List<CharacterModifyBoolNodeData> CharacterModifyBoolNodeDatas = new List<CharacterModifyBoolNodeData>();
    [Header("Speech Message Nodes (Chat Only)")]
    public List<SpeechMessageNodeData> SpeechMessageNodeDatas = new List<SpeechMessageNodeData>();
    [Header("Speech Novell Nodes (Novell Only)")]
    public List<SpeechNovellNodeData> SpeechNovellNodeDatas = new List<SpeechNovellNodeData>();
    [Header("Preview Nodes")]
    public List<PreviewDialogueNodeData> PreviewDialogueNodeDatas = new List<PreviewDialogueNodeData>();
    [Header("Request / Advance Nodes")]
    public List<RequestNodeData> RequestNodeDatas = new List<RequestNodeData>();
    [Header("BG Overlay Nodes")]
    public List<SetBgOverlayNodeData> SetBgOverlayNodeDatas = new List<SetBgOverlayNodeData>();
    [Header("Groups")]
    public List<GroupData> GroupDatas = new List<GroupData>();
    [Header("Remove Sprite From Slot Nodes")]
    public List<RemoveSpriteFromSlotNodeData> RemoveSpriteFromSlotNodeDatas = new List<RemoveSpriteFromSlotNodeData>();
    [Header("Translate Character Nodes")]
    public List<TranslateCharacterSpriteNodeData> TranslateCharacterSpriteNodeDatas = new List<TranslateCharacterSpriteNodeData>();
    [Header("Phone Control Nodes")]
    public List<PhoneControlNodeData> PhoneControlNodeDatas = new List<PhoneControlNodeData>();
    [Header("Set Chat Header Nodes")]
    public List<SetChatHeaderNodeData> SetChatHeaderNodeDatas = new List<SetChatHeaderNodeData>();
}
