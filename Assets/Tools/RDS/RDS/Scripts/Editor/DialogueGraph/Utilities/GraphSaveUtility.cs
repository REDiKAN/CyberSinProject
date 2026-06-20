using DialogueSystem;
using DialogueSystem.Editor;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

public class GraphSaveUtility
{
    private DialogueGraphView targetGraphView;
    private DialogueContainer containerCache;

    private List<BaseNode> GetNodes() => targetGraphView.nodes.ToList().Cast<BaseNode>().ToList();
    private List<Edge> GetEdges() => targetGraphView.edges.ToList();

    public static GraphSaveUtility GetInstance(DialogueGraphView targetGraphView)
        { return new GraphSaveUtility { targetGraphView = targetGraphView }; }

    #region Saving

    public void SaveGraph(string fileName)
    {
        DialogueSettingsData settings = LoadDialogueSettings();

        bool useAutoSave = settings != null && settings.General.enableAutoSaveLocation &&
                           !string.IsNullOrEmpty(settings.General.autoSaveFolderPath) &&
                           settings.IsValidSavePath(settings.General.autoSaveFolderPath);

        string savePath = useAutoSave
            ? Path.Combine(settings.GetFullPath(), $"{fileName}.asset").Replace("\\", "/")
            : EditorUtility.SaveFilePanelInProject("Save Dialogue", fileName, "asset", "Save dialogue asset");

        if (string.IsNullOrEmpty(savePath)) return;

        AssetDatabase.StartAssetEditing();
        try
        {
            var dialogueContainer = ScriptableObject.CreateInstance<DialogueContainer>();

            SaveNodes(dialogueContainer);
            SaveExposedProperties(dialogueContainer);

            AssetDatabase.CreateAsset(dialogueContainer, savePath);
            AssetDatabase.SaveAssetIfDirty(dialogueContainer);
        }
        finally { AssetDatabase.StopAssetEditing(); }

        EditorUtility.DisplayDialog("Success", $"Graph saved as {fileName}", "OK");
    }

    private void SaveNodes(DialogueContainer dialogueContainer)
    {
        dialogueContainer.BaseCharacterGuid = targetGraphView.BaseCharacterGuid;
        var edgesList = targetGraphView.edges.ToList();
        var connectedPorts = edgesList.Where(x => x.input.node != null).ToArray();

        foreach (var edge in connectedPorts)
        {
            var outputNode = edge.output.node as BaseNode;
            var inputNode = edge.input.node as BaseNode;
            dialogueContainer.NodeLinks.Add(new NodeLinkData
            {
                BaseNodeGuid = outputNode.GUID,
                PortName = edge.output.portName,
                TargetNodeGuid = inputNode.GUID,
                TargetPortName = edge.input.portName
            });
        }

        foreach (var node in GetNodes())
        {
            if (node.EntryPoint)
            {
                dialogueContainer.EntryNodeData = new EntryNodeData
                {
                    Guid = node.GUID,
                    Position = node.GetPosition().position
                };
            }
            else if (node is SpeechNodeText speechNodeText)
            {
                dialogueContainer.SpeechNodeDatas.Add(new SpeechNodeData
                {
                    Guid = speechNodeText.GUID,
                    DialogueText = speechNodeText.DialogueText,
                    Position = node.GetPosition().position,
                    AudioClipGuid = "",
                    SpeakerGuid = speechNodeText.Speaker ? AssetDatabaseHelper.GetAssetGuid(speechNodeText.Speaker) : "",
                    SpeakerName = speechNodeText.Speaker ? speechNodeText.Speaker.name : "",
                    NodeType = "SpeechNodeText"
                });
            }
            else if (node is SpeechNodeAudio speechNodeAudio)
            {
                dialogueContainer.SpeechNodeDatas.Add(new SpeechNodeData
                {
                    Guid = speechNodeAudio.GUID,
                    DialogueText = "",
                    Position = node.GetPosition().position,
                    AudioClipGuid = speechNodeAudio.AudioClip ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(speechNodeAudio.AudioClip)) : "",
                    SpeakerGuid = speechNodeAudio.Speaker ? AssetDatabaseHelper.GetAssetGuid(speechNodeAudio.Speaker) : "",
                    NodeType = "SpeechNodeAudio"
                });
            }
            else if (node is SpeechNodeImage speechNodeImage)
            {
                dialogueContainer.SpeechNodeImageDatas.Add(new SpeechNodeImageData
                {
                    Guid = speechNodeImage.GUID,
                    Position = node.GetPosition().position,
                    ImageSpriteGuid = speechNodeImage.ImageSprite ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(speechNodeImage.ImageSprite)) : "",
                    ImageSpritePath = speechNodeImage.ImageSprite ? GetResourcePath(speechNodeImage.ImageSprite) : "",
                    SpeakerName = speechNodeImage.Speaker ? speechNodeImage.Speaker.name : "",
                    SpeakerGuid = speechNodeImage.Speaker ? AssetDatabaseHelper.GetAssetGuid(speechNodeImage.Speaker) : "",
                    NodeType = "SpeechNodeImage"
                });
            }
            else if (node is OptionNodeText optionNodeText)
            {
                dialogueContainer.OptionNodeDatas.Add(new OptionNodeData
                {
                    Guid = optionNodeText.GUID,
                    ResponseText = optionNodeText.ResponseText,
                    Position = node.GetPosition().position,
                    AudioClipGuid = "",
                    NodeType = "OptionNodeText"
                });
            }
            else if (node is OptionNodeAudio optionNodeAudio)
            {
                dialogueContainer.OptionNodeDatas.Add(new OptionNodeData
                {
                    Guid = optionNodeAudio.GUID,
                    ResponseText = "",
                    Position = node.GetPosition().position,
                    AudioClipGuid = optionNodeAudio.AudioClip ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(optionNodeAudio.AudioClip)) : "",
                    NodeType = "OptionNodeAudio"
                });
            }
            else if (node is OptionNodeImage optionNodeImage)
            {
                dialogueContainer.OptionNodeImageDatas.Add(new OptionNodeImageData
                {
                    Guid = optionNodeImage.GUID,
                    Position = node.GetPosition().position,
                    ImageSpriteGuid = optionNodeImage.ImageSprite ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(optionNodeImage.ImageSprite)) : "",
                    NodeType = "OptionNodeImage"
                });
            }
            else if (node is IntConditionNode intConditionNode)
            {
                dialogueContainer.IntConditionNodeDatas.Add(new IntConditionNodeData
                {
                    Guid = intConditionNode.GUID,
                    Position = node.GetPosition().position,
                    SelectedProperty = intConditionNode.SelectedProperty,
                    Comparison = intConditionNode.Comparison,
                    CompareValue = intConditionNode.CompareValue
                });
            }
            else if (node is StringConditionNode stringConditionNode)
            {
                dialogueContainer.StringConditionNodeDatas.Add(new StringConditionNodeData
                {
                    Guid = stringConditionNode.GUID,
                    Position = node.GetPosition().position,
                    SelectedProperty = stringConditionNode.SelectedProperty,
                    Comparison = (DialogueSystem.StringComparisonType)stringConditionNode.Comparison,
                    CompareValue = stringConditionNode.CompareValue
                });
            }
            else if (node is ModifyIntNode modifyIntNode)
            {
                dialogueContainer.ModifyIntNodeDatas.Add(new ModifyIntNodeData
                {
                    Guid = modifyIntNode.GUID,
                    Position = node.GetPosition().position,
                    SelectedProperty = modifyIntNode.SelectedProperty,
                    Operator = modifyIntNode.Operator,
                    Value = modifyIntNode.Value
                });
            }
            else if (node is EndNode endNode)
            {
                dialogueContainer.EndNodeDatas.Add(new EndNodeData
                {
                    Guid = endNode.GUID,
                    Position = node.GetPosition().position,
                    NextDialogueName = endNode.GetNextDialoguePath(),
                    ShouldEndDialogue = endNode.ShouldEndDialogue,
                    DialogueEndName = endNode.DialogueEndName
                });
            }
            else if (node is EventNode eventNode)
            {
                dialogueContainer.EventNodeDatas.Add(new EventNodeData
                {
                    Guid = eventNode.GUID,
                    Position = node.GetPosition().position,
                    Event = eventNode.RuntimeEvent
                });
            }
            else if (node is CharacterIntConditionNode charIntCond)
            {
                dialogueContainer.CharacterIntConditionNodeDatas.Add(new CharacterIntConditionNodeData
                {
                    Guid = charIntCond.GUID,
                    Position = node.GetPosition().position,
                    CharacterAssetGuid = charIntCond.CharacterAsset ? AssetDatabaseHelper.GetAssetGuid(charIntCond.CharacterAsset) : "",
                    CharacterName = charIntCond.CharacterAsset ? charIntCond.CharacterAsset.name : "",
                    SelectedVariable = charIntCond.SelectedVariable,
                    Comparison = charIntCond.Comparison,
                    CompareValue = charIntCond.CompareValue
                });
            }
            else if (node is CharacterModifyIntNode charModify)
            {
                dialogueContainer.CharacterModifyIntNodeDatas.Add(new CharacterModifyIntNodeData
                {
                    Guid = charModify.GUID,
                    Position = node.GetPosition().position,
                    CharacterAssetGuid = charModify.CharacterAsset ? AssetDatabaseHelper.GetAssetGuid(charModify.CharacterAsset) : "",
                    CharacterName = charModify.CharacterAsset ? charModify.CharacterAsset.name : "",
                    SelectedVariable = charModify.SelectedVariable,
                    Operator = charModify.Operator,
                    Value = charModify.Value
                });
            }
            else if (node is CharacterStringConditionNode stringCond)
            {
                dialogueContainer.CharacterStringConditionNodeDatas.Add(new CharacterStringConditionNodeData
                {
                    Guid = stringCond.GUID,
                    Position = node.GetPosition().position,
                    CharacterAssetGuid = stringCond.CharacterAsset ? AssetDatabaseHelper.GetAssetGuid(stringCond.CharacterAsset) : "",
                    CharacterName = stringCond.CharacterAsset ? stringCond.CharacterAsset.name : "",
                    SelectedVariable = stringCond.SelectedVariable,
                    Comparison = stringCond.Comparison,
                    CompareValue = stringCond.CompareValue
                });
            }
            else if (node is CharacterModifyStringNode stringMod)
            {
                dialogueContainer.CharacterModifyStringNodeDatas.Add(new CharacterModifyStringNodeData
                {
                    Guid = stringMod.GUID,
                    Position = node.GetPosition().position,
                    CharacterAssetGuid = stringMod.CharacterAsset ? AssetDatabaseHelper.GetAssetGuid(stringMod.CharacterAsset) : "",
                    CharacterName = stringMod.CharacterAsset ? stringMod.CharacterAsset.name : "",
                    SelectedVariable = stringMod.SelectedVariable,
                    Operator = stringMod.Operator,
                    Value = stringMod.Value
                });
            }
            else if (node is CharacterFloatConditionNode floatCond)
            {
                dialogueContainer.CharacterFloatConditionNodeDatas.Add(new CharacterFloatConditionNodeData
                {
                    Guid = floatCond.GUID,
                    Position = node.GetPosition().position,
                    CharacterAssetGuid = floatCond.CharacterAsset ? AssetDatabaseHelper.GetAssetGuid(floatCond.CharacterAsset) : "",
                    CharacterName = floatCond.CharacterAsset ? floatCond.CharacterAsset.name : "",
                    SelectedVariable = floatCond.SelectedVariable,
                    Comparison = floatCond.Comparison,
                    CompareValue = floatCond.CompareValue
                });
            }
            else if (node is CharacterModifyFloatNode floatMod)
            {
                dialogueContainer.CharacterModifyFloatNodeDatas.Add(new CharacterModifyFloatNodeData
                {
                    Guid = floatMod.GUID,
                    Position = node.GetPosition().position,
                    CharacterAssetGuid = floatMod.CharacterAsset ? AssetDatabaseHelper.GetAssetGuid(floatMod.CharacterAsset) : "",
                    CharacterName = floatMod.CharacterAsset ? floatMod.CharacterAsset.name : "",
                    SelectedVariable = floatMod.SelectedVariable,
                    Operator = floatMod.Operator,
                    Value = floatMod.Value
                });
            }
            else if (node is CharacterBoolConditionNode boolCond)
            {
                dialogueContainer.CharacterBoolConditionNodeDatas.Add(new CharacterBoolConditionNodeData
                {
                    Guid = boolCond.GUID,
                    Position = node.GetPosition().position,
                    CharacterAssetGuid = boolCond.CharacterAsset ? AssetDatabaseHelper.GetAssetGuid(boolCond.CharacterAsset) : "",
                    CharacterName = boolCond.CharacterAsset ? boolCond.CharacterAsset.name : "",
                    SelectedVariable = boolCond.SelectedVariable,
                    Comparison = boolCond.Comparison,
                    CompareValue = boolCond.CompareValue
                });
            }
            else if (node is CharacterModifyBoolNode boolMod)
            {
                dialogueContainer.CharacterModifyBoolNodeDatas.Add(new CharacterModifyBoolNodeData
                {
                    Guid = boolMod.GUID,
                    Position = node.GetPosition().position,
                    CharacterAssetGuid = boolMod.CharacterAsset ? AssetDatabaseHelper.GetAssetGuid(boolMod.CharacterAsset) : "",
                    CharacterName = boolMod.CharacterAsset ? boolMod.CharacterAsset.name : "",
                    SelectedVariable = boolMod.SelectedVariable,
                    Operator = boolMod.Operator
                });
            }
            else if (node is DebugLogNode debugLog)
            {
                dialogueContainer.DebugLogNodeDatas.Add(new DebugLogNodeData
                {
                    Guid = debugLog.GUID,
                    Position = node.GetPosition().position,
                    MessageText = debugLog.MessageText
                });
            }
            else if (node is DebugWarningNode debugWarn)
            {
                dialogueContainer.DebugWarningNodeDatas.Add(new DebugWarningNodeData
                {
                    Guid = debugWarn.GUID,
                    Position = node.GetPosition().position,
                    MessageText = debugWarn.MessageText
                });
            }
            else if (node is DebugErrorNode debugErr)
            {
                dialogueContainer.DebugErrorNodeDatas.Add(new DebugErrorNodeData
                {
                    Guid = debugErr.GUID,
                    Position = node.GetPosition().position,
                    MessageText = debugErr.MessageText
                });
            }
            else if (node is SpeechNodeRandText speechRandNode)
            {
                dialogueContainer.SpeechRandNodeDatas.Add(new SpeechRandNodeData
                {
                    Guid = speechRandNode.GUID,
                    Position = node.GetPosition().position,
                    SpeakerGuid = speechRandNode.Speaker ? AssetDatabaseHelper.GetAssetGuid(speechRandNode.Speaker) : "",
                    SpeakerName = speechRandNode.Speaker ? speechRandNode.Speaker.name : "",
                    Variants = speechRandNode.GetVariants()
                });
            }
            else if (node is RandomBranchNode randomBranchNode)
            {
                dialogueContainer.RandomBranchNodeDatas.Add(new RandomBranchNodeData
                {
                    Guid = randomBranchNode.GUID,
                    Position = node.GetPosition().position,
                    Variants = randomBranchNode.GetVariants()
                });
            }
            else if (node is NoteNode noteNode)
            {
                dialogueContainer.NoteNodeDatas.Add(new NoteNodeData
                {
                    Guid = noteNode.GUID,
                    Position = node.GetPosition().position,
                    NoteText = noteNode.NoteText,
                    BackgroundColor = noteNode.BackgroundColor,
                    ConnectedNodeGuids = noteNode.ConnectedNodeGuids
                });
            }
            else if (node is TimerNode timerNode)
            {
                dialogueContainer.TimerNodeDatas.Add(new TimerNodeData
                {
                    Guid = timerNode.GUID,
                    Position = node.GetPosition().position,
                    DurationSeconds = timerNode.DurationSeconds
                });
            }
            else if (node is PauseNode pauseNode)
            {
                dialogueContainer.PauseNodeDatas.Add(new PauseNodeData
                {
                    Guid = pauseNode.GUID,
                    Position = node.GetPosition().position,
                    DurationSeconds = pauseNode.DurationSeconds
                });
            }
            else if (node is WireNode wireNode)
            {
                dialogueContainer.WireNodeDatas.Add(new WireNodeData
                {
                    Guid = wireNode.GUID,
                    Position = node.GetPosition().position
                });
            }
            else if (node is CharacterButtonPressNode charButtonPressNode)
            {
                dialogueContainer.CharacterButtonPressNodeDatas.Add(new CharacterButtonPressNodeData
                {
                    Guid = charButtonPressNode.GUID,
                    Position = node.GetPosition().position,
                    RequireButtonPress = charButtonPressNode.RequireButtonPress
                });
            }
            else if (node is SwitchUIModeNode uiSwitchNode)
            {
                dialogueContainer.SwitchUIModeNodeDatas.Add(new SwitchUIModeNodeData
                {
                    Guid = uiSwitchNode.GUID,
                    Position = node.GetPosition().position,
                    TargetUIModeIndex = uiSwitchNode.GetTargetUIModeIndex()
                });
            }
            else if (node is DialogueSystem.Editor.SubDialogueNode subDialogueNode)
            {
                dialogueContainer.SubDialogueNodeDatas.Add(new SubDialogueNodeData
                {
                    Guid = subDialogueNode.GUID,
                    Position = node.GetPosition().position,
                    SubDialogueGuid = subDialogueNode.SubDialogueContainer ? AssetDatabaseHelper.GetAssetGuid(subDialogueNode.SubDialogueContainer) : "",
                    SubDialoguePath = GetResourcePathForContainer(subDialogueNode.SubDialogueContainer)
                });
            }
            else if (node is ShowSpriteInSlot showSpriteInSlot)
            {
                dialogueContainer.ShowSpriteInSlotNodeDatas.Add(new ShowSpriteInSlotNodeData
                {
                    Guid = showSpriteInSlot.GUID,
                    Position = node.GetPosition().position,
                    DisplayMode = showSpriteInSlot.DisplayMode,
                    CharacterGuid = showSpriteInSlot.CharacterGuid,
                    SlotIndex = showSpriteInSlot.SlotIndex,
                    SpriteAddress = showSpriteInSlot.SpriteAddress,
                    Flipped = showSpriteInSlot.Flipped,
                    Hue = showSpriteInSlot.Hue,
                    Saturation = showSpriteInSlot.Saturation,
                    Brightness = showSpriteInSlot.Brightness,
                    HeightScale = showSpriteInSlot._heightScale
                });
            }
            else if (node is SetBackgroundNode setBackgroundNode)
            {
                string spriteGuid = "";
                if (setBackgroundNode.BackgroundSprite != null)
                {
                    string assetPath = AssetDatabase.GetAssetPath(setBackgroundNode.BackgroundSprite);
                    if (!string.IsNullOrEmpty(assetPath))
                    {
                        spriteGuid = AssetDatabase.AssetPathToGUID(assetPath);
                    }
                }
                dialogueContainer.SetBackgroundNodeDatas.Add(new SetBackgroundNodeData
                {
                    Guid = setBackgroundNode.GUID,
                    Position = node.GetPosition().position,
                    SpriteGuid = spriteGuid
                });
            }
            else if (node is ClearBackgroundNode clearBackgroundNode)
            {
                dialogueContainer.ClearBackgroundNodeDatas.Add(new ClearBackgroundNodeData
                {
                    Guid = clearBackgroundNode.GUID,
                    Position = node.GetPosition().position
                });
            }
            else if (node is SpeechMessageNode msgNode)
            {
                dialogueContainer.SpeechMessageNodeDatas.Add(new SpeechMessageNodeData
                {
                    Guid = msgNode.GUID,
                    DialogueText = msgNode.DialogueText,
                    Position = node.GetPosition().position,
                    AudioClipGuid = msgNode.AudioClip ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(msgNode.AudioClip)) : "",
                    SpeakerGuid = msgNode.Speaker ? AssetDatabaseHelper.GetAssetGuid(msgNode.Speaker) : "",
                    SpeakerName = msgNode.Speaker ? msgNode.Speaker.name : "",
                    SelectedAvatarName = msgNode.SelectedAvatarName
                });
            }
            else if (node is SpeechNovellNode novNode)
            {
                dialogueContainer.SpeechNovellNodeDatas.Add(new SpeechNovellNodeData
                {
                    Guid = novNode.GUID,
                    DialogueText = novNode.DialogueText,
                    Position = node.GetPosition().position,
                    AudioClipGuid = novNode.AudioClip ? AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(novNode.AudioClip)) : "",
                    SpeakerGuid = novNode.Speaker ? AssetDatabaseHelper.GetAssetGuid(novNode.Speaker) : "",
                    SpeakerName = novNode.Speaker ? novNode.Speaker.name : "",
                    FocusOnSpeaker = novNode.FocusOnSpeaker,
                });
            }
            else if (node is PreviewDialogueNode previewNode)
            {
                dialogueContainer.PreviewDialogueNodeDatas.Add(new PreviewDialogueNodeData
                {
                    Guid = previewNode.GUID,
                    Position = node.GetPosition().position
                });
            }
            else if (node is RequestNode requestNode)
            {
                dialogueContainer.RequestNodeDatas.Add(new RequestNodeData
                {
                    Guid = requestNode.GUID,
                    Position = node.GetPosition().position,
                    AdvanceMode = requestNode.AdvanceMode
                });
            }
            else if (node is SetBgOverlayNode bgOverlayNode)
            {
                dialogueContainer.SetBgOverlayNodeDatas.Add(new SetBgOverlayNodeData
                {
                    Guid = bgOverlayNode.GUID,
                    Position = node.GetPosition().position,
                    SpriteAddress = bgOverlayNode.SpriteAddress ?? string.Empty
                });
            }
            else if (node is RemoveSpriteFromSlot removeNode)
            {
                dialogueContainer.RemoveSpriteFromSlotNodeDatas.Add(new RemoveSpriteFromSlotNodeData
                {
                    Guid = removeNode.GUID,
                    Position = node.GetPosition().position,
                    RemoveMode = removeNode.RemoveMode,
                    SlotIndex = removeNode.SlotIndex
                });
            }
            else if (node is TranslateCharacterSpriteNode transNode)
            {
                dialogueContainer.TranslateCharacterSpriteNodeDatas.Add(new TranslateCharacterSpriteNodeData
                {
                    Guid = transNode.GUID,
                    Position = node.GetPosition().position,
                    SlotIndex = transNode.SlotIndex,
                    Mode = transNode.Mode,
                    Offset = transNode.Offset,
                    Duration = transNode.Duration
                });
            }
            else if (node is PhoneControlNode phoneNode)
            {
                dialogueContainer.PhoneControlNodeDatas.Add(new PhoneControlNodeData
                {
                    Guid = phoneNode.GUID,
                    Position = node.GetPosition().position,
                    Action = phoneNode.Action
                });
            }
            else if (node is SetChatHeaderNode chatHeaderNode)
            {
                dialogueContainer.SetChatHeaderNodeDatas.Add(new SetChatHeaderNodeData
                {
                    Guid = chatHeaderNode.GUID,
                    Position = node.GetPosition().position,
                    HeaderName = chatHeaderNode.HeaderName ?? string.Empty,
                    AvatarSpriteAddress = chatHeaderNode.AvatarSpriteAddress ?? string.Empty,
                    AvatarSpriteGuid = chatHeaderNode.CurrentAvatarSprite != null ? AssetDatabaseHelper.GetAssetGuid(chatHeaderNode.CurrentAvatarSprite) : string.Empty
                });
            }
        }
    }

    private string GetResourcePath(Sprite sprite)
    {
        if (sprite == null) return "";
        string path = AssetDatabase.GetAssetPath(sprite);
        if (string.IsNullOrEmpty(path))
        {
            Debug.LogError($"Cannot get asset path for sprite '{sprite.name}'");
            return "";
        }
        // Проверяем, что спрайт находится в папке Resources
        if (!path.StartsWith("Assets/Resources/"))
        {
            Debug.LogError($"Sprite '{sprite.name}' must be in Assets/Resources folder to be loaded at runtime! Current path: {path}");
            return "";
        }
        // Убираем "Assets/Resources/"
        path = path.Substring("Assets/Resources/".Length);
        // Убираем расширение файла
        int dotIndex = path.LastIndexOf('.');
        if (dotIndex > 0)
        {
            path = path.Substring(0, dotIndex);
        }
        return path;
    }

    private string GetResourcePathForContainer(DialogueContainer container)
    {
        if (container == null) return "";
        string path = AssetDatabase.GetAssetPath(container);
        if (string.IsNullOrEmpty(path))
        {
            Debug.LogError($"Cannot get asset path for DialogueContainer '{container.name}'");
            return "";
        }
        // Проверяем, что контейнер находится в папке Resources
        if (!path.StartsWith("Assets/Resources/"))
        {
            Debug.LogError($"DialogueContainer '{container.name}' must be in Assets/Resources folder to be loaded at runtime! Current path: {path}");
            return "";
        }
        // Убираем "Assets/Resources/"
        path = path.Substring("Assets/Resources/".Length);
        // Убираем расширение файла
        int dotIndex = path.LastIndexOf('.');
        if (dotIndex > 0)
        {
            path = path.Substring(0, dotIndex);
        }
        return path;
    }


    /// <summary>
    /// Сохранение свойств черной доски
    /// </summary>
    private void SaveExposedProperties(DialogueContainer dialogueContainer)
    {
        // Очистка старых данных
        dialogueContainer.ExposedProperties.Clear(); // для обратной совместимости, если используется
        dialogueContainer.IntExposedProperties.Clear();
        dialogueContainer.StringExposedProperties.Clear();

        // Сохранение актуальных данных
        dialogueContainer.IntExposedProperties.AddRange(targetGraphView.IntExposedProperties);
        dialogueContainer.StringExposedProperties.AddRange(targetGraphView.StringExposedProperties);
    }
    #endregion

    #region Loading
    /// <summary>
    /// Загрузка графа из файла
    /// </summary>
    public void LoadGraph(string fileName)
    {
        containerCache = RdsEditorAssetLoader.LoadDialogue(fileName);
        if (containerCache == null)
        {
            EditorUtility.DisplayDialog("File Not Found", "Target dialogue graph file does not exist", "OK");
            return;
        }

        ClearGraph();
        CreateNodes();
        ConnectNodes();
        CreateExposedProperties();
        EditorUtility.DisplayDialog("Success", $"Graph {fileName} loaded", "OK");
    }

    /// <summary>
    /// Создает узлы из загруженных данных
    /// </summary>
    private void CreateNodes()
    {
        if (containerCache.EntryNodeData != null)
        {
            var entryNode = GetNodes().FirstOrDefault(x => x.EntryPoint);
            if (entryNode != null)
            {
                entryNode.GUID = containerCache.EntryNodeData.Guid;
                entryNode.SetPosition(new Rect(containerCache.EntryNodeData.Position, targetGraphView.DefaultNodeSize));
            }
        }

        foreach (var nodeData in containerCache.SpeechNodeDatas)
        {
            BaseNode tempNode = null;
            switch (nodeData.NodeType)
            {
                case "SpeechNodeText":
                    tempNode = NodeFactory.CreateSpeechNodeText(nodeData.Position);
                    if (tempNode is SpeechNode speechNodeText)
                        speechNodeText.SetDialogueText(nodeData.DialogueText);
                    break;
                case "SpeechNodeAudio":
                    tempNode = NodeFactory.CreateSpeechNodeAudio(nodeData.Position);
                    break;
                default:
                    tempNode = NodeFactory.CreateSpeechNode(nodeData.Position);
                    if (tempNode is SpeechNode speechNode)
                        speechNode.SetDialogueText(nodeData.DialogueText);
                    break;
            }
            tempNode.GUID = nodeData.Guid;
            if (!string.IsNullOrEmpty(nodeData.AudioClipGuid))
            {
                var audioClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(nodeData.AudioClipGuid));
                if (tempNode is SpeechNode speechNode)
                    speechNode.AudioClip = audioClip;
            }
            if (!string.IsNullOrEmpty(nodeData.SpeakerGuid))
            {
                var speaker = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(nodeData.SpeakerGuid);
                if (tempNode is SpeechNode speechNode)
                    speechNode.SetSpeaker(speaker);
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.SpeechNodeImageDatas)
        {
            var tempNode = NodeFactory.CreateSpeechNodeImage(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is SpeechNodeImage speechNodeImage)
            {
                Sprite imageSprite = null;
                if (!string.IsNullOrEmpty(nodeData.ImageSpriteGuid))
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(nodeData.ImageSpriteGuid);
                    if (!string.IsNullOrEmpty(assetPath))
                    {
                        imageSprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                    }
                }
                if (imageSprite == null && !string.IsNullOrEmpty(nodeData.ImageSpritePath))
                {
                    string cleanPath = nodeData.ImageSpritePath;
                    if (cleanPath.EndsWith(".sprite")) cleanPath = cleanPath.Substring(0, cleanPath.Length - 7);
                    imageSprite = RdsEditorAssetLoader.LoadSprite(cleanPath);
                }
                speechNodeImage.ImageSprite = imageSprite;
                if (speechNodeImage.imageField != null && imageSprite != null)
                    speechNodeImage.imageField.SetValueWithoutNotify(imageSprite);

                CharacterData speaker = null;
                if (!string.IsNullOrEmpty(nodeData.SpeakerGuid))
                    speaker = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(nodeData.SpeakerGuid);
                else if (!string.IsNullOrEmpty(nodeData.SpeakerName))
                    speaker = CharacterManager.Instance?.GetCharacter(nodeData.SpeakerName);

                speechNodeImage.SetSpeaker(speaker);
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.OptionNodeDatas)
        {
            BaseNode tempNode = null;
            switch (nodeData.NodeType)
            {
                case "OptionNodeText":
                    tempNode = NodeFactory.CreateOptionNodeText(nodeData.Position);
                    if (tempNode is OptionNode optionNodeText)
                        optionNodeText.SetResponseText(nodeData.ResponseText);
                    break;
                case "OptionNodeAudio":
                    tempNode = NodeFactory.CreateOptionNodeAudio(nodeData.Position);
                    break;
                default:
                    tempNode = NodeFactory.CreateOptionNode(nodeData.Position);
                    if (tempNode is OptionNode optionNode)
                        optionNode.SetResponseText(nodeData.ResponseText);
                    break;
            }
            tempNode.GUID = nodeData.Guid;
            if (!string.IsNullOrEmpty(nodeData.AudioClipGuid))
            {
                var audioClip = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(nodeData.AudioClipGuid));
                if (tempNode is OptionNode optionNode)
                    optionNode.AudioClip = audioClip;
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.OptionNodeImageDatas)
        {
            var tempNode = NodeFactory.CreateOptionNodeImage(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (!string.IsNullOrEmpty(nodeData.ImageSpriteGuid))
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(nodeData.ImageSpriteGuid);
                if (!string.IsNullOrEmpty(assetPath))
                {
                    var imageSprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                    if (imageSprite != null && tempNode is OptionNodeImage optionNodeImage)
                    {
                        optionNodeImage.ImageSprite = imageSprite;
                        if (optionNodeImage.imageField != null)
                            optionNodeImage.imageField.SetValueWithoutNotify(imageSprite);
                    }
                }
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.IntConditionNodeDatas)
        {
            var tempNode = NodeFactory.CreateIntConditionNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is IntConditionNode intConditionNode)
            {
                intConditionNode.SelectedProperty = nodeData.SelectedProperty;
                intConditionNode.Comparison = nodeData.Comparison;
                intConditionNode.CompareValue = nodeData.CompareValue;
            }
            targetGraphView.AddElement(tempNode);
            if (tempNode is IntConditionNode icn)
                icn.UpdateUIFromData();
        }

        foreach (var nodeData in containerCache.StringConditionNodeDatas)
        {
            var tempNode = NodeFactory.CreateStringConditionNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is StringConditionNode stringConditionNode)
            {
                stringConditionNode.SelectedProperty = nodeData.SelectedProperty;
                stringConditionNode.Comparison = (StringConditionNode.StringComparisonType)nodeData.Comparison;
                stringConditionNode.CompareValue = nodeData.CompareValue;
            }
            targetGraphView.AddElement(tempNode);
            if (tempNode is StringConditionNode scn)
                scn.UpdateUIFromData();
        }

        foreach (var nodeData in containerCache.ModifyIntNodeDatas)
        {
            var tempNode = NodeFactory.CreateModifyIntNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is ModifyIntNode modifyIntNode)
            {
                modifyIntNode.SelectedProperty = nodeData.SelectedProperty;
                modifyIntNode.Operator = nodeData.Operator;
                modifyIntNode.Value = nodeData.Value;
                modifyIntNode.UpdateUIFromData();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.EndNodeDatas)
        {
            var tempNode = NodeFactory.CreateEndNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is EndNode endNodeEditor)
            {
                endNodeEditor.SetNextDialogueFromPath(nodeData.NextDialogueName);
                endNodeEditor.ShouldEndDialogue = nodeData.ShouldEndDialogue;
                endNodeEditor.DialogueEndName = nodeData.DialogueEndName ?? "";
                endNodeEditor.UpdateUIFromData();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.EventNodeDatas)
        {
            var tempNode = new EventNode();
            tempNode.Initialize(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            tempNode.RuntimeEvent = nodeData.Event;
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.CharacterIntConditionNodeDatas)
        {
            var tempNode = NodeFactory.CreateCharacterIntConditionNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is CharacterIntConditionNode n)
            {
                if (!string.IsNullOrEmpty(nodeData.CharacterAssetGuid))
                    n.CharacterAsset = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(nodeData.CharacterAssetGuid);

                if (n.CharacterAsset == null && !string.IsNullOrEmpty(nodeData.CharacterName))
                {
                    n.CharacterAsset = CharacterManager.Instance?.GetCharacter(nodeData.CharacterName);
                    if (n.CharacterAsset == null)
                        n.CharacterAsset = RdsEditorAssetLoader.LoadCharacter($"Characters/{nodeData.CharacterName}");
                }

                n.SelectedVariable = nodeData.SelectedVariable;
                n.Comparison = nodeData.Comparison;
                n.CompareValue = nodeData.CompareValue;
                n.UpdateUIFromData();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.CharacterModifyIntNodeDatas)
        {
            var tempNode = NodeFactory.CreateCharacterModifyIntNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is CharacterModifyIntNode n)
            {
                if (!string.IsNullOrEmpty(nodeData.CharacterAssetGuid))
                    n.CharacterAsset = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(nodeData.CharacterAssetGuid);

                if (n.CharacterAsset == null && !string.IsNullOrEmpty(nodeData.CharacterName))
                {
                    n.CharacterAsset = CharacterManager.Instance?.GetCharacter(nodeData.CharacterName);
                    if (n.CharacterAsset == null)
                        n.CharacterAsset = RdsEditorAssetLoader.LoadCharacter($"Characters/{nodeData.CharacterName}");
                }

                n.SelectedVariable = nodeData.SelectedVariable;
                n.Operator = nodeData.Operator;
                n.Value = nodeData.Value;
                n.UpdateUIFromData();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.CharacterStringConditionNodeDatas)
        {
            var tempNode = NodeFactory.CreateCharacterStringConditionNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is CharacterStringConditionNode n)
            {
                if (!string.IsNullOrEmpty(nodeData.CharacterAssetGuid))
                    n.CharacterAsset = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(nodeData.CharacterAssetGuid);

                if (n.CharacterAsset == null && !string.IsNullOrEmpty(nodeData.CharacterName))
                {
                    n.CharacterAsset = CharacterManager.Instance?.GetCharacter(nodeData.CharacterName);
                    if (n.CharacterAsset == null)
                        n.CharacterAsset = RdsEditorAssetLoader.LoadCharacter($"Characters/{nodeData.CharacterName}");
                }

                n.SelectedVariable = nodeData.SelectedVariable;
                n.Comparison = n.Comparison;
                n.CompareValue = nodeData.CompareValue;
                n.UpdateUIFromData();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.CharacterModifyStringNodeDatas)
        {
            var tempNode = NodeFactory.CreateCharacterModifyStringNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is CharacterModifyStringNode n)
            {
                if (!string.IsNullOrEmpty(nodeData.CharacterAssetGuid))
                    n.CharacterAsset = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(nodeData.CharacterAssetGuid);

                if (n.CharacterAsset == null && !string.IsNullOrEmpty(nodeData.CharacterName))
                {
                    n.CharacterAsset = CharacterManager.Instance?.GetCharacter(nodeData.CharacterName);
                    if (n.CharacterAsset == null)
                        n.CharacterAsset = RdsEditorAssetLoader.LoadCharacter($"Characters/{nodeData.CharacterName}");
                }

                n.SelectedVariable = nodeData.SelectedVariable;
                n.Operator = nodeData.Operator;
                n.Value = nodeData.Value;
                n.UpdateUIFromData();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.CharacterFloatConditionNodeDatas)
        {
            var tempNode = NodeFactory.CreateCharacterFloatConditionNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is CharacterFloatConditionNode n)
            {
                if (!string.IsNullOrEmpty(nodeData.CharacterAssetGuid))
                    n.CharacterAsset = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(nodeData.CharacterAssetGuid);

                if (n.CharacterAsset == null && !string.IsNullOrEmpty(nodeData.CharacterName))
                {
                    n.CharacterAsset = CharacterManager.Instance?.GetCharacter(nodeData.CharacterName);
                    if (n.CharacterAsset == null)
                        n.CharacterAsset = RdsEditorAssetLoader.LoadCharacter($"Characters/{nodeData.CharacterName}");
                }

                n.SelectedVariable = nodeData.SelectedVariable;
                n.Comparison = n.Comparison;
                n.CompareValue = nodeData.CompareValue;
                n.UpdateUIFromData();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.CharacterModifyFloatNodeDatas)
        {
            var tempNode = NodeFactory.CreateCharacterModifyFloatNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is CharacterModifyFloatNode n)
            {
                if (!string.IsNullOrEmpty(nodeData.CharacterAssetGuid))
                    n.CharacterAsset = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(nodeData.CharacterAssetGuid);

                if (n.CharacterAsset == null && !string.IsNullOrEmpty(nodeData.CharacterName))
                {
                    n.CharacterAsset = CharacterManager.Instance?.GetCharacter(nodeData.CharacterName);
                    if (n.CharacterAsset == null)
                        n.CharacterAsset = RdsEditorAssetLoader.LoadCharacter($"Characters/{nodeData.CharacterName}");
                }

                n.SelectedVariable = nodeData.SelectedVariable;
                n.Operator = nodeData.Operator;
                n.Value = nodeData.Value;
                n.UpdateUIFromData();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.CharacterBoolConditionNodeDatas)
        {
            var tempNode = NodeFactory.CreateCharacterBoolConditionNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is CharacterBoolConditionNode n)
            {
                if (!string.IsNullOrEmpty(nodeData.CharacterAssetGuid))
                    n.CharacterAsset = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(nodeData.CharacterAssetGuid);

                if (n.CharacterAsset == null && !string.IsNullOrEmpty(nodeData.CharacterName))
                {
                    n.CharacterAsset = CharacterManager.Instance?.GetCharacter(nodeData.CharacterName);
                    if (n.CharacterAsset == null)
                        n.CharacterAsset = RdsEditorAssetLoader.LoadCharacter($"Characters/{nodeData.CharacterName}");
                }

                n.SelectedVariable = nodeData.SelectedVariable;
                n.Comparison = n.Comparison;
                n.CompareValue = nodeData.CompareValue;
                n.UpdateUIFromData();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.CharacterModifyBoolNodeDatas)
        {
            var tempNode = NodeFactory.CreateCharacterModifyBoolNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is CharacterModifyBoolNode n)
            {
                if (!string.IsNullOrEmpty(nodeData.CharacterAssetGuid))
                    n.CharacterAsset = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(nodeData.CharacterAssetGuid);

                if (n.CharacterAsset == null && !string.IsNullOrEmpty(nodeData.CharacterName))
                {
                    n.CharacterAsset = CharacterManager.Instance?.GetCharacter(nodeData.CharacterName);
                    if (n.CharacterAsset == null)
                        n.CharacterAsset = RdsEditorAssetLoader.LoadCharacter($"Characters/{nodeData.CharacterName}");
                }

                n.SelectedVariable = nodeData.SelectedVariable;
                n.Operator = n.Operator;
                n.UpdateUIFromData();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.DebugLogNodeDatas)
        {
            var node = new DebugLogNode();
            node.Initialize(nodeData.Position);
            node.GUID = nodeData.Guid;
            node.MessageText = nodeData.MessageText;
            if (node._previewLabel != null) node._previewLabel.text = nodeData.MessageText;
            targetGraphView.AddElement(node);
        }

        foreach (var nodeData in containerCache.DebugWarningNodeDatas)
        {
            var node = new DebugWarningNode();
            node.Initialize(nodeData.Position);
            node.GUID = nodeData.Guid;
            node.MessageText = nodeData.MessageText;
            if (node._previewLabel != null) node._previewLabel.text = nodeData.MessageText;
            targetGraphView.AddElement(node);
        }

        foreach (var nodeData in containerCache.DebugErrorNodeDatas)
        {
            var node = new DebugErrorNode();
            node.Initialize(nodeData.Position);
            node.GUID = nodeData.Guid;
            node.MessageText = nodeData.MessageText;
            if (node._previewLabel != null) node._previewLabel.text = nodeData.MessageText;
            targetGraphView.AddElement(node);
        }

        foreach (var nodeData in containerCache.SpeechRandNodeDatas)
        {
            var tempNode = NodeFactory.CreateSpeechNodeRandText(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            CharacterData speaker = null;
            if (!string.IsNullOrEmpty(nodeData.SpeakerGuid))
                speaker = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(nodeData.SpeakerGuid);
            else if (!string.IsNullOrEmpty(nodeData.SpeakerName))
                speaker = CharacterManager.Instance?.GetCharacter(nodeData.SpeakerName);

            tempNode.SetSpeaker(speaker);
            tempNode.LoadVariants(nodeData.Variants);
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.RandomBranchNodeDatas)
        {
            var tempNode = NodeFactory.CreateRandomBranchNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is RandomBranchNode randomBranchNode)
            {
                randomBranchNode.LoadVariants(nodeData.Variants);
                randomBranchNode.RefreshPorts();
                randomBranchNode.RefreshExpandedState();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.NoteNodeDatas)
        {
            var tempNode = NodeFactory.CreateNoteNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is NoteNode noteNode)
            {
                noteNode.SetNoteText(nodeData.NoteText);
                noteNode.SetBackgroundColor(nodeData.BackgroundColor);
                noteNode.ConnectedNodeGuids = nodeData.ConnectedNodeGuids ?? new List<string>();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.TimerNodeDatas)
        {
            var tempNode = NodeFactory.CreateTimerNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            tempNode.SetDuration(nodeData.DurationSeconds);
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.PauseNodeDatas)
        {
            var tempNode = NodeFactory.CreatePauseNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            tempNode.SetDuration(nodeData.DurationSeconds);
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.WireNodeDatas)
        {
            var tempNode = NodeFactory.CreateWireNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.CharacterButtonPressNodeDatas)
        {
            var tempNode = NodeFactory.CreateCharacterButtonPressNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is CharacterButtonPressNode node)
            {
                node.RequireButtonPress = nodeData.RequireButtonPress;
                if (node.buttonPressToggle != null)
                    node.buttonPressToggle.SetValueWithoutNotify(node.RequireButtonPress);
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.SwitchUIModeNodeDatas)
        {
            var tempNode = NodeFactory.CreateSwitchUIModeNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is SwitchUIModeNode uiNode)
            {
                uiNode.TargetUIMode = (SwitchUIModeNode.UIMode)Mathf.Clamp(nodeData.TargetUIModeIndex, 0, 1);
                if (uiNode.uiModeDropdown != null)
                {
                    var options = new List<string> { "📱 Messenger", "📖 VisualNovel" };
                    uiNode.uiModeDropdown.SetValueWithoutNotify(options[(int)uiNode.TargetUIMode]);
                }
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.SubDialogueNodeDatas)
        {
            var tempNode = NodeFactory.CreateSubDialogueNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is SubDialogueNode subNode)
            {
                if (!string.IsNullOrEmpty(nodeData.SubDialogueGuid))
                    subNode.SubDialogueContainer = AssetDatabaseHelper.LoadAssetFromGuid<DialogueContainer>(nodeData.SubDialogueGuid);
                if (subNode.SubDialogueContainer == null && !string.IsNullOrEmpty(nodeData.SubDialoguePath))
                    subNode.SubDialogueContainer = RdsEditorAssetLoader.LoadDialogue(nodeData.SubDialoguePath);
                subNode.UpdateOutputPorts();
                if (subNode.containerField != null)
                    subNode.containerField.SetValueWithoutNotify(subNode.SubDialogueContainer);
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.ShowSpriteInSlotNodeDatas)
        {
            var tempNode = NodeFactory.CreateShowSpriteInSlot(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is ShowSpriteInSlot showSpriteNode)
            {
                showSpriteNode.DisplayMode = nodeData.DisplayMode;
                showSpriteNode.CharacterGuid = nodeData.CharacterGuid;
                showSpriteNode.SlotIndex = Mathf.Clamp(nodeData.SlotIndex, 0, 3);
                showSpriteNode.SpriteAddress = nodeData.SpriteAddress;
                showSpriteNode.Flipped = nodeData.Flipped;
                showSpriteNode.Hue = nodeData.Hue;
                showSpriteNode.Saturation = nodeData.Saturation;
                showSpriteNode.Brightness = nodeData.Brightness;
                showSpriteNode._heightScale = nodeData.HeightScale;
                showSpriteNode.UpdateUIFromData();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.SetBackgroundNodeDatas)
        {
            var tempNode = NodeFactory.CreateSetBackgroundNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is SetBackgroundNode setBackgroundNode)
            {
                if (!string.IsNullOrEmpty(nodeData.SpriteGuid))
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(nodeData.SpriteGuid);
                    if (!string.IsNullOrEmpty(assetPath))
                    {
                        setBackgroundNode.BackgroundSprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                    }
                }
                setBackgroundNode.UpdateUIFromData();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.ClearBackgroundNodeDatas)
        {
            var tempNode = NodeFactory.CreateClearBackgroundNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.SpeechMessageNodeDatas)
        {
            var tempNode = NodeFactory.CreateSpeechMessageNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is SpeechMessageNode msgNode)
            {
                msgNode.SetDialogueText(nodeData.DialogueText);
                if (!string.IsNullOrEmpty(nodeData.SpeakerGuid))
                {
                    var speaker = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(nodeData.SpeakerGuid);
                    msgNode.SetSpeaker(speaker);
                }
                msgNode.SelectedAvatarName = nodeData.SelectedAvatarName;
                msgNode.UpdateAvatarDropdown();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.SpeechNovellNodeDatas)
        {
            var tempNode = NodeFactory.CreateSpeechNovellNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is SpeechNovellNode novNode)
            {
                novNode.SetDialogueText(nodeData.DialogueText);
                if (!string.IsNullOrEmpty(nodeData.SpeakerGuid))
                {
                    var speaker = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(nodeData.SpeakerGuid);
                    novNode.SetSpeaker(speaker);
                }
                novNode.FocusOnSpeaker = nodeData.FocusOnSpeaker;
                novNode.UpdateFocusToggleState();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.PreviewDialogueNodeDatas)
        {
            var tempNode = NodeFactory.CreatePreviewDialogueNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.RequestNodeDatas)
        {
            var tempNode = NodeFactory.CreateRequestNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is RequestNode rNode)
            {
                rNode.AdvanceMode = nodeData.AdvanceMode;
                rNode.UpdateUIFromData();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.SetBgOverlayNodeDatas)
        {
            var tempNode = NodeFactory.CreateSetBgOverlayNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is SetBgOverlayNode overlayNode)
            {
                overlayNode.SpriteAddress = nodeData.SpriteAddress;
                overlayNode.UpdateUIFromData();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.RemoveSpriteFromSlotNodeDatas)
        {
            var tempNode = NodeFactory.CreateRemoveSpriteFromSlot(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is RemoveSpriteFromSlot removeNode)
            {
                removeNode.RemoveMode = nodeData.RemoveMode;
                removeNode.SlotIndex = Mathf.Clamp(nodeData.SlotIndex, 0, 3);
                removeNode.UpdateUIFromData();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.TranslateCharacterSpriteNodeDatas)
        {
            var tempNode = NodeFactory.CreateTranslateCharacterSpriteNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            tempNode.SlotIndex = nodeData.SlotIndex;
            tempNode.Mode = nodeData.Mode;
            tempNode.Offset = nodeData.Offset;
            tempNode.Duration = nodeData.Duration;
            tempNode.UpdateUIFromData();
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.PhoneControlNodeDatas)
        {
            var tempNode = NodeFactory.CreatePhoneControlNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            tempNode.Action = nodeData.Action;
            tempNode.UpdateUIFromData();
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.SetChatHeaderNodeDatas)
        {
            var tempNode = NodeFactory.CreateSetChatHeaderNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is SetChatHeaderNode chatNode)
            {
                Sprite loadedSprite = null;
                if (!string.IsNullOrEmpty(nodeData.AvatarSpriteGuid))
                    loadedSprite = AssetDatabaseHelper.LoadAssetFromGuid<Sprite>(nodeData.AvatarSpriteGuid);

                chatNode.ApplyLoadedData(nodeData.HeaderName, nodeData.AvatarSpriteAddress, loadedSprite);
            }
            targetGraphView.AddElement(tempNode);
        }
    }

    private void ConnectNodes()
    {
        try
        {
            var nodeList = GetNodes().ToList();
            for (int i = 0; i < nodeList.Count; i++)
            {
                var connections = containerCache.NodeLinks.Where(x => x.BaseNodeGuid == nodeList[i].GUID).ToList();
                foreach (var connection in connections)
                {
                    var targetNodeGuid = connection.TargetNodeGuid;
                    var targetNode = nodeList.FirstOrDefault(x => x.GUID == targetNodeGuid);
                    if (targetNode == null)
                    {
                        Debug.LogWarning($"Target node not found for GUID: {targetNodeGuid}");
                        continue;
                    }

                    Port outputPort = null;
                    if (nodeList[i] is SpeechNode speechNode)
                    {
                        foreach (var port in speechNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = speechNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            speechNode.outputContainer.Add(outputPort);
                            speechNode.RefreshPorts();
                            speechNode.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is SpeechNodeRandText speechRandNode)
                    {
                        foreach (var port in speechRandNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = speechRandNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(float));
                            outputPort.portName = connection.PortName;
                            speechRandNode.outputContainer.Add(outputPort);
                            speechRandNode.RefreshPorts();
                            speechRandNode.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is OptionNode optionNode)
                        outputPort = optionNode.outputContainer[0].Q<Port>();
                    else if (nodeList[i] is EntryNode entryNode)
                        outputPort = entryNode.outputContainer[0].Q<Port>();
                    else if (nodeList[i] is IntConditionNode || nodeList[i] is StringConditionNode)
                    {
                        foreach (var port in nodeList[i].outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                            Debug.LogWarning($"Port '{connection.PortName}' not found on condition node {nodeList[i].GUID}");
                    }
                    else if (nodeList[i] is SwitchUIModeNode chatSwitchNode)
                    {
                        outputPort = chatSwitchNode.outputContainer.Children().OfType<Port>()
                            .FirstOrDefault(p => p.portName == connection.PortName);
                    }
                    else
                    {
                        outputPort = nodeList[i].outputContainer.Children().OfType<Port>()
                            .FirstOrDefault(p => p.portName == connection.PortName);

                        if (outputPort == null && nodeList[i].outputContainer.childCount > 0)
                            outputPort = nodeList[i].outputContainer[0] as Port;
                    }
                    Port inputPort = null;

                    if (!string.IsNullOrEmpty(connection.TargetPortName))
                    {
                        foreach (var port in targetNode.inputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.TargetPortName)
                            {
                                inputPort = portElement;
                                break;
                            }
                        }
                    }

                    if (inputPort == null && targetNode.inputContainer.childCount > 0)
                        inputPort = targetNode.inputContainer[0] as Port;

                    if (outputPort != null && inputPort != null)
                        LinkNodes(outputPort, inputPort);
                    else
                        Debug.LogWarning($"Failed to connect {nodeList[i].GUID} -> {targetNodeGuid}. outputPort: {outputPort != null}, inputPort: {inputPort != null}");
                }
            }
        }
        catch (Exception e) { Debug.LogError($"Error connecting nodes: {e.Message}\n{e.StackTrace}"); }
    }

    /// <summary>
    /// Связывание двух портов
    /// </summary>
    private void LinkNodes(Port output, Port input)
    {
        var tempEdge = new Edge { output = output, input = input };

        tempEdge.input.Connect(tempEdge);
        tempEdge.output.Connect(tempEdge);

        targetGraphView.Add(tempEdge);
    }

    /// <summary>
    /// Восстановление свойств черной доски
    /// </summary>
    private void CreateExposedProperties()
    {
        targetGraphView.ClearBlackBoardAndExposedProperties();

        foreach (var prop in containerCache.IntExposedProperties)
        {
            var newProp = new IntExposedProperty
            {
                PropertyName = prop.PropertyName,
                IntValue = prop.IntValue,
                MinValue = prop.MinValue,
                MaxValue = prop.MaxValue
            };
            targetGraphView.IntExposedProperties.Add(newProp);
            targetGraphView.AddIntPropertyToBlackBoard(newProp);
        }

        foreach (var prop in containerCache.StringExposedProperties)
        {
            var newProp = new StringExposedProperty
            {
                PropertyName = prop.PropertyName,
                StringValue = prop.StringValue
            };
            targetGraphView.StringExposedProperties.Add(newProp);
            targetGraphView.AddStringPropertyToBlackBoard(newProp);
        }

        var propertyNodes = targetGraphView.nodes.ToList().OfType<IPropertyNode>();
        foreach (var node in propertyNodes)
            node.RefreshPropertyDropdown();
    }

    /// <summary>
    /// Очистка текущего графа перед загрузкой
    /// </summary>
    private void ClearGraph()
    {
        var groupsToRemove = targetGraphView.graphElements.OfType<DialogueGroup>().ToList();

        foreach (var group in groupsToRemove) targetGraphView.RemoveElement(group);

        foreach (var node in GetNodes().Where(node => !node.EntryPoint).ToList())
        {
            var edgesToRemove = GetEdges().Where(x => x.input.node == node || x.output.node == node).ToList();

            foreach (var edge in edgesToRemove) targetGraphView.RemoveElement(edge);

            targetGraphView.RemoveElement(node);
        }
    }
    #endregion

    /// <summary>
    /// Загружает граф из уже загруженного DialogueContainer
    /// </summary>
    public void LoadGraphFromContainer(DialogueContainer container)
    {
        if (container == null)
        {
            Debug.LogError("Cannot load null container");
            return;
        }

        targetGraphView.containerCache = container;
        targetGraphView.ClearUndoRedoStacks();
        containerCache = container;

        ClearGraph();
        CreateNodes();
        ConnectNodes();
        CreateGroups();
        CreateExposedProperties();

        targetGraphView._textLodController?.InvalidateCache();
    }

    private void CreateGroups()
    {
        if (containerCache == null) return;

        var nodesByGuid = new Dictionary<string, BaseNode>();
        foreach (var node in targetGraphView.nodes.OfType<BaseNode>())
            if (!string.IsNullOrEmpty(node.GUID))
                nodesByGuid[node.GUID] = node;

        foreach (var groupData in containerCache.GroupDatas)
        {
            var group = new DialogueGroup(groupData.Title, groupData.Guid, groupData.Position, targetGraphView);
            group.SetBackgroundColor(groupData.BackgroundColor);
            targetGraphView.AddElement(group);

            foreach (var nodeGuid in groupData.NodeGuids)
                if (nodesByGuid.TryGetValue(nodeGuid, out var node))
                    group.AddElement(node);
        }
    }

    private DialogueSettingsData LoadDialogueSettings()
    {
        string[] guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            return AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(path);
        }
        return null;
    }

    private void SaveGroups(DialogueContainer container)
    {
        container.GroupDatas.Clear();
        var groups = targetGraphView.graphElements.OfType<DialogueGroup>().ToList();
        foreach (var group in groups)
        {
            var groupData = new DialogueSystem.GroupData
            {
                Guid = group.GroupGuid,
                Title = group.title,
                Position = group.GetPosition().position,
                BackgroundColor = group.BackgroundColor
            };

            foreach (var element in group.containedElements)
                if (element is BaseNode node)
                    groupData.NodeGuids.Add(node.GUID);

            container.GroupDatas.Add(groupData);
        }
    }
    public void SaveGraphToExistingContainer(DialogueContainer existingContainer)
    {
        if (existingContainer == null)
        {
            Debug.LogError("Cannot save to null container");
            return;
        }
        int actualNodeCount = targetGraphView.nodes.ToList().Count(n => n is BaseNode bn && !bn.EntryPoint);
        if (actualNodeCount == 0)
        {
            Debug.LogError("[GraphSaveUtility] Save aborted: GraphView is empty. Preventing data wipe.");
            return;
        }
        AssetDatabase.StartAssetEditing();
        try
        {
            existingContainer.NodeLinks.Clear();
            existingContainer.SpeechNodeDatas.Clear();
            existingContainer.SpeechNodeImageDatas.Clear();
            existingContainer.OptionNodeDatas.Clear();
            existingContainer.OptionNodeImageDatas.Clear();
            existingContainer.IntConditionNodeDatas.Clear();
            existingContainer.StringConditionNodeDatas.Clear();
            existingContainer.ModifyIntNodeDatas.Clear();
            existingContainer.EndNodeDatas.Clear();
            existingContainer.EventNodeDatas.Clear();
            existingContainer.DebugLogNodeDatas.Clear();
            existingContainer.DebugWarningNodeDatas.Clear();
            existingContainer.DebugErrorNodeDatas.Clear();
            existingContainer.CharacterIntConditionNodeDatas.Clear();
            existingContainer.CharacterModifyIntNodeDatas.Clear();
            existingContainer.CharacterButtonPressNodeDatas.Clear();
            existingContainer.SpeechRandNodeDatas.Clear();
            existingContainer.RandomBranchNodeDatas.Clear();
            existingContainer.NoteNodeDatas.Clear();
            existingContainer.TimerNodeDatas.Clear();
            existingContainer.PauseNodeDatas.Clear();
            existingContainer.WireNodeDatas.Clear();
            existingContainer.SwitchUIModeNodeDatas.Clear();
            existingContainer.SubDialogueNodeDatas.Clear();
            existingContainer.ShowSpriteInSlotNodeDatas.Clear();
            existingContainer.IntExposedProperties.Clear();
            existingContainer.StringExposedProperties.Clear();
            existingContainer.SetBackgroundNodeDatas.Clear();
            existingContainer.ClearBackgroundNodeDatas.Clear();
            existingContainer.CharacterStringConditionNodeDatas.Clear();
            existingContainer.CharacterModifyStringNodeDatas.Clear();
            existingContainer.CharacterFloatConditionNodeDatas.Clear();
            existingContainer.CharacterModifyFloatNodeDatas.Clear();
            existingContainer.CharacterBoolConditionNodeDatas.Clear();
            existingContainer.CharacterModifyBoolNodeDatas.Clear();
            existingContainer.SpeechMessageNodeDatas.Clear();
            existingContainer.SpeechNovellNodeDatas.Clear();
            existingContainer.PreviewDialogueNodeDatas.Clear();
            existingContainer.RequestNodeDatas.Clear();
            existingContainer.SetBgOverlayNodeDatas.Clear();
            existingContainer.RemoveSpriteFromSlotNodeDatas.Clear();
            existingContainer.TranslateCharacterSpriteNodeDatas.Clear();
            existingContainer.PhoneControlNodeDatas.Clear();
            existingContainer.SetChatHeaderNodeDatas.Clear();
            targetGraphView.ClearUndoRedoStacks();
            SaveNodes(existingContainer);
            SaveExposedProperties(existingContainer);
            EditorUtility.SetDirty(existingContainer);
            AssetDatabase.SaveAssetIfDirty(existingContainer);
            SaveGroups(existingContainer);
        }
        finally { AssetDatabase.StopAssetEditing(); }
    }
}
