using DialogueSystem.Editor;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class NodeFactory
{
    public static BaseNode CreateNode(Type nodeType, Vector2 position)
    {
        if (nodeType == typeof(EntryNode))
            return CreateEntryNode(position);
        else if (nodeType == typeof(SpeechNode))
            return CreateSpeechNode(position);
        else if (nodeType == typeof(SpeechNodeText))
            return CreateSpeechNodeText(position);
        else if (nodeType == typeof(SpeechNodeAudio))
            return CreateSpeechNodeAudio(position);
        else if (nodeType == typeof(SpeechNodeImage))
            return CreateSpeechNodeImage(position);
        else if (nodeType == typeof(SpeechNodeRandText))
            return CreateSpeechNodeRandText(position);
        else if (nodeType == typeof(OptionNode))
            return CreateOptionNode(position);
        else if (nodeType == typeof(OptionNodeText))
            return CreateOptionNodeText(position);
        else if (nodeType == typeof(OptionNodeAudio))
            return CreateOptionNodeAudio(position);
        else if (nodeType == typeof(OptionNodeImage))
            return CreateOptionNodeImage(position);
        else if (nodeType == typeof(IntConditionNode))
            return CreateIntConditionNode(position);
        else if (nodeType == typeof(StringConditionNode))
            return CreateStringConditionNode(position);
        else if (nodeType == typeof(ModifyIntNode))
            return CreateModifyIntNode(position);
        else if (nodeType == typeof(EndNode))
            return CreateEndNode(position);
        else if (nodeType == typeof(EventNode))
            return CreateEventNode(position);
        else if (nodeType == typeof(CharacterIntConditionNode))
            return CreateCharacterIntConditionNode(position);
        else if (nodeType == typeof(CharacterModifyIntNode))
            return CreateCharacterModifyIntNode(position);
        else if (nodeType == typeof(DebugLogNode))
            return CreateDebugLogNode(position);
        else if (nodeType == typeof(DebugWarningNode))
            return CreateDebugWarningNode(position);
        else if (nodeType == typeof(DebugErrorNode))
            return CreateDebugErrorNode(position);
        else if (nodeType == typeof(RandomBranchNode))
            return CreateRandomBranchNode(position);
        if (nodeType == typeof(NoteNode))
            return CreateNoteNode(position);
        else if (nodeType == typeof(TimerNode))
            return CreateTimerNode(position);
        else if (nodeType == typeof(PauseNode))
            return CreatePauseNode(position);
        else if (nodeType == typeof(WireNode))
            return CreateWireNode(position);
        else if (nodeType == typeof(CharacterButtonPressNode))
            return CreateCharacterButtonPressNode(position);
        else if (nodeType == typeof(SwitchUIModeNode))
            return CreateSwitchUIModeNode(position);
        else if (nodeType == typeof(ChangeChatIconNode))
            return CreateChangeChatIconNode(position);
        else if (nodeType == typeof(ChangeChatNameNode))
            return CreateChangeChatNameNode(position);
        else if (nodeType == typeof(SubDialogueNode))
            return CreateSubDialogueNode(position);
        else if (nodeType == typeof(ShowSpriteInSlot))
            return CreateShowSpriteInSlot(position);
        else if (nodeType == typeof(SetBackgroundNode))
            return CreateSetBackgroundNode(position);
        else if (nodeType == typeof(ClearBackgroundNode))
            return CreateClearBackgroundNode(position);
        else if (nodeType == typeof(CharacterStringConditionNode)) 
            return CreateCharacterStringConditionNode(position);
        else if (nodeType == typeof(CharacterModifyStringNode)) 
            return CreateCharacterModifyStringNode(position);
        else if (nodeType == typeof(CharacterFloatConditionNode)) 
            return CreateCharacterFloatConditionNode(position);
        else if (nodeType == typeof(CharacterModifyFloatNode)) 
            return CreateCharacterModifyFloatNode(position);
        else if (nodeType == typeof(CharacterBoolConditionNode)) 
            return CreateCharacterBoolConditionNode(position);
        else if (nodeType == typeof(CharacterModifyBoolNode)) 
            return CreateCharacterModifyBoolNode(position);
        else if (nodeType == typeof(SpeechMessageNode))
            return CreateSpeechMessageNode(position);
        else if (nodeType == typeof(SpeechNovellNode))
            return CreateSpeechNovellNode(position);
        else if (nodeType == typeof(PreviewDialogueNode))
            return CreatePreviewDialogueNode(position);
        else if (nodeType == typeof(RequestNode))
            return CreateRequestNode(position);
        else if (nodeType == typeof(SetBgOverlayNode))
            return CreateSetBgOverlayNode(position);
        else if (nodeType == typeof(RemoveSpriteFromSlot))
            return CreateRemoveSpriteFromSlot(position);
        else if (nodeType == typeof(TranslateCharacterSpriteNode))
            return CreateTranslateCharacterSpriteNode(position);
        else if (nodeType == typeof(PhoneControlNode))
            return CreatePhoneControlNode(position);
        else
        {
            Debug.LogError($"NodeFactory: Unknown node type {nodeType}");
            return null;
        }
    }
    public static PhoneControlNode CreatePhoneControlNode(Vector2 position)
    { var node = new PhoneControlNode(); node.Initialize(position); return node; }
    public static TranslateCharacterSpriteNode CreateTranslateCharacterSpriteNode(Vector2 position)
    { var node = new TranslateCharacterSpriteNode(); node.Initialize(position); return node; }
    public static RemoveSpriteFromSlot CreateRemoveSpriteFromSlot(Vector2 position)
    { var node = new RemoveSpriteFromSlot(); node.Initialize(position); return node; }
    public static SetBgOverlayNode CreateSetBgOverlayNode(Vector2 position)
    { var node = new SetBgOverlayNode(); node.Initialize(position); return node;}
    public static RequestNode CreateRequestNode(Vector2 position)
    { var node = new RequestNode(); node.Initialize(position); return node; }
    public static PreviewDialogueNode CreatePreviewDialogueNode(Vector2 position)
    { var node = new PreviewDialogueNode(); node.Initialize(position); return node; }
    public static SpeechMessageNode CreateSpeechMessageNode(Vector2 position)
    { var node = new SpeechMessageNode(); node.Initialize(position); return node; }
    public static SpeechNovellNode CreateSpeechNovellNode(Vector2 position)
    { var node = new SpeechNovellNode(); node.Initialize(position); return node; }
    public static CharacterStringConditionNode CreateCharacterStringConditionNode(Vector2 position) 
    { var node = new CharacterStringConditionNode(); node.Initialize(position); return node; }
    public static CharacterModifyStringNode CreateCharacterModifyStringNode(Vector2 position) 
    { var node = new CharacterModifyStringNode(); node.Initialize(position); return node; }
    public static CharacterFloatConditionNode CreateCharacterFloatConditionNode(Vector2 position) 
    { var node = new CharacterFloatConditionNode(); node.Initialize(position); return node; }
    public static CharacterModifyFloatNode CreateCharacterModifyFloatNode(Vector2 position) 
    { var node = new CharacterModifyFloatNode(); node.Initialize(position); return node; }
    public static CharacterBoolConditionNode CreateCharacterBoolConditionNode(Vector2 position) 
    { var node = new CharacterBoolConditionNode(); node.Initialize(position); return node; }
    public static CharacterModifyBoolNode CreateCharacterModifyBoolNode(Vector2 position) 
    { var node = new CharacterModifyBoolNode(); node.Initialize(position); return node; }
    public static SetBackgroundNode CreateSetBackgroundNode(Vector2 position)
    { var node = new SetBackgroundNode(); node.Initialize(position); return node; }

    public static ClearBackgroundNode CreateClearBackgroundNode(Vector2 position)
    { var node = new ClearBackgroundNode(); node.Initialize(position); return node; }

    public static ShowSpriteInSlot CreateShowSpriteInSlot(Vector2 position)
    { var node = new ShowSpriteInSlot(); node.Initialize(position); return node; }

    public static SubDialogueNode CreateSubDialogueNode(Vector2 position)
    {
        var node = new SubDialogueNode();
        node.Initialize(position);
        return node;
    }

    public static BaseNode CreateChangeChatIconNode(Vector2 position)
    {
        var node = new ChangeChatIconNode();
        node.Initialize(position);
        return node;
    }

    public static BaseNode CreateChangeChatNameNode(Vector2 position)
    {
        var node = new ChangeChatNameNode();
        node.Initialize(position);
        return node;
    }

    public static SwitchUIModeNode CreateSwitchUIModeNode(Vector2 position)
    {
        var node = new SwitchUIModeNode();
        node.Initialize(position);
        return node;
    }
    public static CharacterButtonPressNode CreateCharacterButtonPressNode(Vector2 position)
    {
        var node = new CharacterButtonPressNode();
        node.Initialize(position);
        return node;
    }

    public static WireNode CreateWireNode(Vector2 position)
    {
        var node = new WireNode();
        node.Initialize(position);
        return node;
    }

    public static PauseNode CreatePauseNode(Vector2 position)
    {
        var node = new PauseNode();
        node.Initialize(position);
        return node;
    }

    public static TimerNode CreateTimerNode(Vector2 position)
    {
        var node = new TimerNode();
        node.Initialize(position);
        return node;
    }

    public static BaseNode CreateNoteNode(Vector2 position)
    {
        var node = new NoteNode();
        node.Initialize(position);
        node.SetPosition(new Rect(position, new Vector2(300, 150)));
        return node;
    }


    public static EntryNode CreateEntryNode(Vector2 position)
    {
        var node = new EntryNode();
        node.Initialize(position);
        return node;
    }

    public static SpeechNode CreateSpeechNode(Vector2 position)
    {
        var node = new SpeechNode();
        node.Initialize(position);
        return node;
    }

    public static SpeechNodeText CreateSpeechNodeText(Vector2 position)
    {
        var node = new SpeechNodeText();
        node.Initialize(position);
        return node;
    }

    public static SpeechNodeAudio CreateSpeechNodeAudio(Vector2 position)
    {
        var node = new SpeechNodeAudio();
        node.Initialize(position);
        return node;
    }

    public static SpeechNodeImage CreateSpeechNodeImage(Vector2 position)
    {
        var node = new SpeechNodeImage();
        node.Initialize(position);
        return node;
    }

    public static SpeechNodeRandText CreateSpeechNodeRandText(Vector2 position)
    {
        var node = new SpeechNodeRandText();
        node.Initialize(position);
        return node;
    }

    public static OptionNode CreateOptionNode(Vector2 position)
    {
        var node = new OptionNode();
        node.Initialize(position);
        return node;
    }

    public static OptionNodeText CreateOptionNodeText(Vector2 position)
    {
        var node = new OptionNodeText();
        node.Initialize(position);
        return node;
    }

    public static OptionNodeAudio CreateOptionNodeAudio(Vector2 position)
    {
        var node = new OptionNodeAudio();
        node.Initialize(position);
        return node;
    }

    public static OptionNodeImage CreateOptionNodeImage(Vector2 position)
    {
        var node = new OptionNodeImage();
        node.Initialize(position);
        return node;
    }

    public static IntConditionNode CreateIntConditionNode(Vector2 position)
    {
        var node = new IntConditionNode();
        node.Initialize(position);
        return node;
    }

    public static StringConditionNode CreateStringConditionNode(Vector2 position)
    {
        var node = new StringConditionNode();
        node.Initialize(position);
        return node;
    }

    public static ModifyIntNode CreateModifyIntNode(Vector2 position)
    {
        var node = new ModifyIntNode();
        node.Initialize(position);
        return node;
    }

    public static EndNode CreateEndNode(Vector2 position)
    {
        var node = new EndNode();
        node.Initialize(position);
        return node;
    }

    public static EventNode CreateEventNode(Vector2 position)
    {
        var node = new EventNode();
        node.Initialize(position);
        return node;
    }

    public static CharacterIntConditionNode CreateCharacterIntConditionNode(Vector2 position)
    {
        var node = new CharacterIntConditionNode();
        node.Initialize(position);
        return node;
    }

    public static CharacterModifyIntNode CreateCharacterModifyIntNode(Vector2 position)
    {
        var node = new CharacterModifyIntNode();
        node.Initialize(position);
        return node;
    }

    public static DebugLogNode CreateDebugLogNode(Vector2 position)
    {
        var node = new DebugLogNode();
        node.Initialize(position);
        return node;
    }

    public static DebugWarningNode CreateDebugWarningNode(Vector2 position)
    {
        var node = new DebugWarningNode();
        node.Initialize(position);
        return node;
    }

    public static DebugErrorNode CreateDebugErrorNode(Vector2 position)
    {
        var node = new DebugErrorNode();
        node.Initialize(position);
        return node;
    }

    public static RandomBranchNode CreateRandomBranchNode(Vector2 position)
    {
        var node = new RandomBranchNode();
        node.Initialize(position);
        return node;
    }
}