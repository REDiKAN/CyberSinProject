using DialogueSystem;
using DialogueSystem.Editor;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Утилита для сохранения и загрузки диалоговых графов
/// </summary>
public class GraphSaveUtility
{
    private DialogueGraphView targetGraphView;
    private DialogueContainer containerCache;

    private List<BaseNode> GetNodes() => targetGraphView.nodes.ToList().Cast<BaseNode>().ToList();
    private List<Edge> GetEdges() => targetGraphView.edges.ToList();

    /// <summary>
    /// Получение экземпляра утилиты для сохранения
    /// </summary>
    public static GraphSaveUtility GetInstance(DialogueGraphView targetGraphView)
    {
        return new GraphSaveUtility { targetGraphView = targetGraphView };
    }

    #region Saving
    /// <summary>
    /// Сохранение графа в файл
    /// </summary>
    public void SaveGraph(string fileName)
    {
        DialogueSettingsData settings = LoadDialogueSettings();
        string savePath = null;

        // Сначала проверяем, включено ли автосохранение
        bool useAutoSave = false;
        if (settings != null && settings.General.enableAutoSaveLocation)
        {
            // Только если автосохранение включено, проверяем валидность пути
            if (!string.IsNullOrEmpty(settings.General.autoSaveFolderPath) &&
                settings.IsValidSavePath(settings.General.autoSaveFolderPath))
            {
                useAutoSave = true;
            }
        }

        if (useAutoSave)
        {
            string folderPath = settings.GetFullPath();
            savePath = System.IO.Path.Combine(folderPath, $"{fileName}.asset");
            savePath = savePath.Replace("\\", "/");
        }
        else
        {
            // Всегда показываем диалог выбора пути, если автосохранение отключено
            savePath = EditorUtility.SaveFilePanelInProject(
                "Save Dialogue",
                fileName,
                "asset",
                "Save dialogue asset"
            );
        }

        if (string.IsNullOrEmpty(savePath))
            return;

        // Создаем контейнер для данных диалога
        var dialogueContainer = ScriptableObject.CreateInstance<DialogueContainer>();

        // Сохраняем узлы и связи
        SaveNodes(dialogueContainer);

        // Сохраняем свойства черной доски
        SaveExposedProperties(dialogueContainer);

        // Сохраняем ассет
        AssetDatabase.CreateAsset(dialogueContainer, savePath);
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Success", $"Graph saved as {fileName}", "OK");
    }

    /// <summary>
    /// Сохраняет узлы в контейнер
    /// </summary>
    private void SaveNodes(DialogueContainer dialogueContainer)
    {
        dialogueContainer.BaseCharacterGuid = targetGraphView.BaseCharacterGuid;

        // Сохраняем связи между узлами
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
                TargetNodeGuid = inputNode.GUID
            });
        }

        // Сохраняем данные узлов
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
                    DialogueText = "", // Аудио-ноды не используют текст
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
                    ResponseText = "", // Аудио-опции не используют текст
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
                    CharacterName = charModify.CharacterAsset ? charModify.CharacterAsset.name : "",
                    SelectedVariable = charModify.SelectedVariable,
                    Operator = charModify.Operator,
                    Value = charModify.Value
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
                    CharacterName = charButtonPressNode.CharacterAsset ? charButtonPressNode.CharacterAsset.name : "",
                    RequireButtonPress = charButtonPressNode.RequireButtonPress
                });
            }
            else if (node is ChatSwitchNode chatSwitchNode)
            {
                dialogueContainer.ChatSwitchNodeDatas.Add(new ChatSwitchNodeData
                {
                    Guid = chatSwitchNode.GUID,
                    Position = node.GetPosition().position,
                    TargetChatMode = chatSwitchNode.GetTargetChatIndex()
                });
            }
            else if (node is ChangeChatIconNode changeChatIconNode)
            {
                dialogueContainer.ChangeChatIconNodeDatas.Add(new ChangeChatIconNodeData
                {
                    Guid = changeChatIconNode.GUID,
                    Position = node.GetPosition().position,
                    IconSpritePath = changeChatIconNode.ChatIconSprite ? GetResourcePath(changeChatIconNode.ChatIconSprite) : ""
                });
            }
            else if (node is ChangeChatNameNode changeChatNameNode)
            {
                dialogueContainer.ChangeChatNameNodeDatas.Add(new ChangeChatNameNodeData
                {
                    Guid = changeChatNameNode.GUID,
                    Position = node.GetPosition().position,
                    NewChatName = changeChatNameNode.NewChatName
                });
            }
            else if (node is DialogueSystem.Editor.SubDialogueNode subDialogueNode)
            {
                dialogueContainer.SubDialogueNodeDatas.Add(new SubDialogueNodeData
                {
                    Guid = subDialogueNode.GUID,
                    Position = node.GetPosition().position,
                    SubDialogueGuid = subDialogueNode.SubDialogueContainer ?
                        AssetDatabaseHelper.GetAssetGuid(subDialogueNode.SubDialogueContainer) : "",
                    SubDialoguePath = GetResourcePathForContainer(subDialogueNode.SubDialogueContainer)
                });
            }
            else if (node is ShowSpriteInSlot showSpriteInSlot)
            {
                string spriteGuid = "";
                if (showSpriteInSlot.CharacterSprite != null)
                {
                    string assetPath = AssetDatabase.GetAssetPath(showSpriteInSlot.CharacterSprite);
                    if (!string.IsNullOrEmpty(assetPath))
                    {
                        spriteGuid = AssetDatabase.AssetPathToGUID(assetPath);
                    }
                }
                dialogueContainer.ShowSpriteInSlotNodeDatas.Add(new ShowSpriteInSlotNodeData
                {
                    Guid = showSpriteInSlot.GUID,
                    Position = node.GetPosition().position,
                    SpriteGuid = spriteGuid,
                    SlotIndex = showSpriteInSlot.SelectedSlotIndex,
                    Hue = showSpriteInSlot.Hue,
                    Saturation = showSpriteInSlot.Saturation,
                    Brightness = showSpriteInSlot.Brightness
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
            // String Nodes
            else if (node is CharacterStringConditionNode stringCond)
            {
                dialogueContainer.CharacterStringConditionNodeDatas.Add(new CharacterStringConditionNodeData
                {
                    Guid = stringCond.GUID,
                    Position = node.GetPosition().position,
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
                    CharacterName = stringMod.CharacterAsset ? stringMod.CharacterAsset.name : "",
                    SelectedVariable = stringMod.SelectedVariable,
                    Operator = stringMod.Operator,
                    Value = stringMod.Value
                });
            }
            // Float Nodes
            else if (node is CharacterFloatConditionNode floatCond)
            {
                dialogueContainer.CharacterFloatConditionNodeDatas.Add(new CharacterFloatConditionNodeData
                {
                    Guid = floatCond.GUID,
                    Position = node.GetPosition().position,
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
                    CharacterName = floatMod.CharacterAsset ? floatMod.CharacterAsset.name : "",
                    SelectedVariable = floatMod.SelectedVariable,
                    Operator = floatMod.Operator,
                    Value = floatMod.Value
                });
            }
            // Bool Nodes
            else if (node is CharacterBoolConditionNode boolCond)
            {
                dialogueContainer.CharacterBoolConditionNodeDatas.Add(new CharacterBoolConditionNodeData
                {
                    Guid = boolCond.GUID,
                    Position = node.GetPosition().position,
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
                    CharacterName = boolMod.CharacterAsset ? boolMod.CharacterAsset.name : "",
                    SelectedVariable = boolMod.SelectedVariable,
                    Operator = boolMod.Operator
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
                    SpeakerName = msgNode.Speaker ? msgNode.Speaker.name : ""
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
                    SpeakerName = novNode.Speaker ? novNode.Speaker.name : ""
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
        // Восстанавливаем EntryNode
        if (containerCache.EntryNodeData != null)
        {
            var entryNode = GetNodes().FirstOrDefault(x => x.EntryPoint);
            if (entryNode != null)
            {
                entryNode.GUID = containerCache.EntryNodeData.Guid;
                entryNode.SetPosition(new Rect(containerCache.EntryNodeData.Position, targetGraphView.DefaultNodeSize));
            }
        }

        // Создаем SpeechNode
        foreach (var nodeData in containerCache.SpeechNodeDatas)
        {
            BaseNode tempNode = null;
            switch (nodeData.NodeType)
            {
                case "SpeechNodeText":
                    tempNode = NodeFactory.CreateSpeechNodeText(nodeData.Position);
                    if (tempNode is SpeechNode speechNodeText)
                    {
                        speechNodeText.SetDialogueText(nodeData.DialogueText);
                    }
                    break;
                case "SpeechNodeAudio":
                    tempNode = NodeFactory.CreateSpeechNodeAudio(nodeData.Position);
                    break;
                default:
                    tempNode = NodeFactory.CreateSpeechNode(nodeData.Position);
                    if (tempNode is SpeechNode speechNode)
                    {
                        speechNode.SetDialogueText(nodeData.DialogueText);
                    }
                    break;
            }
            tempNode.GUID = nodeData.Guid;

            // Восстанавливаем аудио клип по GUID
            if (!string.IsNullOrEmpty(nodeData.AudioClipGuid))
            {
                var audioClip = AssetDatabase.LoadAssetAtPath<AudioClip>(
                    AssetDatabase.GUIDToAssetPath(nodeData.AudioClipGuid));
                if (tempNode is SpeechNode speechNode)
                {
                    speechNode.AudioClip = audioClip;
                }
            }

            // Восстанавливаем спикера по GUID
            if (!string.IsNullOrEmpty(nodeData.SpeakerGuid))
            {
                var speaker = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(nodeData.SpeakerGuid);
                if (tempNode is SpeechNode speechNode)
                {
                    speechNode.SetSpeaker(speaker);
                }
            }

            targetGraphView.AddElement(tempNode);
        }

        // Создаем SpeechNodeImage
        foreach (var nodeData in containerCache.SpeechNodeImageDatas)
        {
            var tempNode = NodeFactory.CreateSpeechNodeImage(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is SpeechNodeImage speechNodeImage)
            {
                // Исправленная логика загрузки спрайта
                Sprite imageSprite = null;
                // Сначала пробуем загрузить по GUID
                if (!string.IsNullOrEmpty(nodeData.ImageSpriteGuid))
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(nodeData.ImageSpriteGuid);
                    if (!string.IsNullOrEmpty(assetPath))
                    {
                        imageSprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                        if (imageSprite == null)
                        {
                            Debug.LogWarning($"Failed to load sprite by GUID from path: {assetPath}");
                        }
                    }
                }
                // Если не получилось по GUID, пробуем через Resources
                if (imageSprite == null && !string.IsNullOrEmpty(nodeData.ImageSpritePath))
                {
                    string cleanPath = nodeData.ImageSpritePath;
                    // Убираем возможные расширения
                    if (cleanPath.EndsWith(".sprite"))
                        cleanPath = cleanPath.Substring(0, cleanPath.Length - 7);
                    imageSprite = RdsEditorAssetLoader.LoadSprite(cleanPath);
                    if (imageSprite == null)
                    {
                        Debug.LogWarning($"Failed to load sprite from Resources path: {cleanPath}");
                    }
                }
                // Присваиваем спрайт узлу
                speechNodeImage.ImageSprite = imageSprite;
                // Обновляем поле в UI
                if (speechNodeImage.imageField != null && imageSprite != null)
                {
                    speechNodeImage.imageField.SetValueWithoutNotify(imageSprite);
                }
                // Восстанавливаем спикера
                CharacterData speaker = null;
                if (!string.IsNullOrEmpty(nodeData.SpeakerGuid))
                {
                    speaker = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(nodeData.SpeakerGuid);
                }
                else if (!string.IsNullOrEmpty(nodeData.SpeakerName))
                {
                    speaker = CharacterManager.Instance?.GetCharacter(nodeData.SpeakerName);
                }
                speechNodeImage.SetSpeaker(speaker);
                // Дополнительная валидация
                if (imageSprite == null && !string.IsNullOrEmpty(nodeData.ImageSpritePath))
                {
                    Debug.LogWarning($"SpeechImageNode '{nodeData.Guid}' could not load sprite from path '{nodeData.ImageSpritePath}'");
                }
            }
            targetGraphView.AddElement(tempNode);
        }

        // Создаем OptionNode
        foreach (var nodeData in containerCache.OptionNodeDatas)
        {
            BaseNode tempNode = null;
            switch (nodeData.NodeType)
            {
                case "OptionNodeText":
                    tempNode = NodeFactory.CreateOptionNodeText(nodeData.Position);
                    if (tempNode is OptionNode optionNodeText)
                    {
                        optionNodeText.SetResponseText(nodeData.ResponseText);
                    }
                    break;
                case "OptionNodeAudio":
                    tempNode = NodeFactory.CreateOptionNodeAudio(nodeData.Position);
                    break;
                default:
                    tempNode = NodeFactory.CreateOptionNode(nodeData.Position);
                    if (tempNode is OptionNode optionNode)
                    {
                        optionNode.SetResponseText(nodeData.ResponseText);
                    }
                    break;
            }
            tempNode.GUID = nodeData.Guid;

            // Восстанавливаем аудио клип по GUID
            if (!string.IsNullOrEmpty(nodeData.AudioClipGuid))
            {
                var audioClip = AssetDatabase.LoadAssetAtPath<AudioClip>(
                    AssetDatabase.GUIDToAssetPath(nodeData.AudioClipGuid));
                if (tempNode is OptionNode optionNode)
                {
                    optionNode.AudioClip = audioClip;
                }
            }

            targetGraphView.AddElement(tempNode);
        }

        // Создаем OptionNodeImage
        foreach (var nodeData in containerCache.OptionNodeImageDatas)
        {
            var tempNode = NodeFactory.CreateOptionNodeImage(nodeData.Position);
            tempNode.GUID = nodeData.Guid;

            // Загрузка спрайта по GUID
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
                    else if (imageSprite == null)
                        Debug.LogWarning($"Failed to load sprite from GUID path: {assetPath} for OptionNodeImage '{nodeData.Guid}'");
                }
                else Debug.LogWarning($"Invalid asset path for sprite GUID: {nodeData.ImageSpriteGuid} in OptionNodeImage '{nodeData.Guid}'");
            }

            targetGraphView.AddElement(tempNode);
        }

        // Создаем IntConditionNode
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
            // Обновляем UI после добавления в граф
            if (tempNode is IntConditionNode icn)
                icn.UpdateUIFromData();
        }

        // Создаем StringConditionNode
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
            // Обновляем UI после добавления в граф
            if (tempNode is StringConditionNode scn)
                scn.UpdateUIFromData();
        }

        // Создаем ModifyIntNode
        foreach (var nodeData in containerCache.ModifyIntNodeDatas)
        {
            var tempNode = NodeFactory.CreateModifyIntNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is ModifyIntNode modifyIntNode)
            {
                modifyIntNode.SelectedProperty = nodeData.SelectedProperty;
                modifyIntNode.Operator = nodeData.Operator;
                modifyIntNode.Value = nodeData.Value;
                modifyIntNode.UpdateUIFromData(); // ← добавлено
            }
            targetGraphView.AddElement(tempNode);
        }

        // Создаем EndNode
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
                n.CharacterAsset = CharacterManager.Instance?.GetCharacter(nodeData.CharacterName);

                if (n.CharacterAsset == null && !string.IsNullOrEmpty(nodeData.CharacterName))
                    n.CharacterAsset = RdsEditorAssetLoader.LoadCharacter($"Characters/{nodeData.CharacterName}");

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
                n.CharacterAsset = CharacterManager.Instance?.GetCharacter(nodeData.CharacterName);
                n.SelectedVariable = nodeData.SelectedVariable;
                n.Operator = nodeData.Operator;
                n.Value = nodeData.Value;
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
                CharacterData character = null;
                // 1. Сначала пытаемся загрузить через CharacterManager
                if (CharacterManager.Instance != null && !string.IsNullOrEmpty(nodeData.CharacterName))
                {
                    character = CharacterManager.Instance.GetCharacter(nodeData.CharacterName);
                }
                // 2. Если не получилось, ищем напрямую через AssetDatabase
                if (character == null && !string.IsNullOrEmpty(nodeData.CharacterName))
                {
                    string[] characterGuids = AssetDatabase.FindAssets($"t:CharacterData {nodeData.CharacterName}");
                    if (characterGuids.Length > 0)
                    {
                        string characterPath = AssetDatabase.GUIDToAssetPath(characterGuids[0]);
                        character = AssetDatabase.LoadAssetAtPath<CharacterData>(characterPath);
                    }
                }
                node.CharacterAsset = character;
                node.RequireButtonPress = nodeData.RequireButtonPress;
                // 3. Обновляем UI через метод UpdateUIFromData
                if (node.characterField != null)
                    node.characterField.SetValueWithoutNotify(character);
                if (node.buttonPressToggle != null)
                    node.buttonPressToggle.SetValueWithoutNotify(node.RequireButtonPress);
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.ChatSwitchNodeDatas.ToList())
        {
            var existingNode = GetNodes().FirstOrDefault(n => n.GUID == nodeData.Guid);
            BaseNode tempNode;
            if (existingNode != null)
            {
                tempNode = existingNode;
                tempNode.SetPosition(new Rect(nodeData.Position, targetGraphView.DefaultNodeSize));
            }
            else
            {
                tempNode = NodeFactory.CreateChatSwitchNode(nodeData.Position);
                tempNode.GUID = nodeData.Guid;
                targetGraphView.AddElement(tempNode);
            }

            if (tempNode is ChatSwitchNode chatSwitchNode)
            {
                chatSwitchNode.TargetChatMode = (ChatSwitchNode.ChatMode)Mathf.Clamp(nodeData.TargetChatMode, 0, 1);

                if (chatSwitchNode.chatModeDropdown != null)
                {
                    var options = new List<string> { "📱 Chat (Мессенджер)", "📖 Novell (Визуальная новелла)" };
                    chatSwitchNode.chatModeDropdown.SetValueWithoutNotify(options[(int)chatSwitchNode.TargetChatMode]);
                }
            }
        }

        foreach (var nodeData in containerCache.ChangeChatIconNodeDatas)
        {
            var tempNode = new ChangeChatIconNode();
            tempNode.Initialize(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            // Восстанавливаем спрайт
            if (!string.IsNullOrEmpty(nodeData.IconSpritePath))
            {
                string resourcePath = nodeData.IconSpritePath;
                // Убираем возможные расширения в пути
                if (resourcePath.EndsWith(".sprite"))
                    resourcePath = resourcePath.Substring(0, resourcePath.Length - 7);
                // Загружаем спрайт из Resources
                var sprite = RdsEditorAssetLoader.LoadSprite(resourcePath);
                // Если не получилось через Resources, пробуем через AssetDatabase
                if (sprite == null)
                {
                    string fullPath = $"Assets/Resources/{resourcePath}";
                    sprite = AssetDatabase.LoadAssetAtPath<Sprite>(fullPath);
                    // Попытка с расширениями изображений
                    if (sprite == null)
                    {
                        string[] extensions = { ".png", ".jpg", ".jpeg", ".tga", ".bmp" };
                        foreach (var ext in extensions)
                        {
                            sprite = AssetDatabase.LoadAssetAtPath<Sprite>(fullPath + ext);
                            if (sprite != null) break;
                        }
                    }
                }
                if (tempNode is ChangeChatIconNode iconNode)
                {
                    iconNode.ChatIconSprite = sprite;
                    iconNode.UpdateUI();
                }
                if (sprite == null)
                {
                    Debug.LogWarning($"Sprite not found at path: {resourcePath}");
                }
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.ChangeChatNameNodeDatas)
        {
            var tempNode = NodeFactory.CreateChangeChatNameNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is ChangeChatNameNode nameNode)
            {
                nameNode.NewChatName = string.IsNullOrEmpty(nodeData.NewChatName) ? "New Chat Name" : nodeData.NewChatName;
                nameNode.UpdateUI();
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.SubDialogueNodeDatas)
        {
            var tempNode = NodeFactory.CreateSubDialogueNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;

            if (tempNode is SubDialogueNode subNode)
            {
                // 1. Сначала загрузка по GUID (приоритет)
                if (!string.IsNullOrEmpty(nodeData.SubDialogueGuid))
                {
                    subNode.SubDialogueContainer = AssetDatabaseHelper.LoadAssetFromGuid<DialogueContainer>(nodeData.SubDialogueGuid);
                }

                // 2. Если не получилось, загрузка по пути
                if (subNode.SubDialogueContainer == null && !string.IsNullOrEmpty(nodeData.SubDialoguePath))
                {
                    subNode.SubDialogueContainer = RdsEditorAssetLoader.LoadDialogue(nodeData.SubDialoguePath);
                }

                // 3. КРИТИЧНО: Обновить порты ПОСЛЕ загрузки контейнера
                subNode.UpdateOutputPorts();

                // 4. Обновить UI поле
                if (subNode.containerField != null)
                {
                    subNode.containerField.SetValueWithoutNotify(subNode.SubDialogueContainer);
                }
            }
            targetGraphView.AddElement(tempNode);
        }

        foreach (var nodeData in containerCache.ShowSpriteInSlotNodeDatas)
        {
            var tempNode = NodeFactory.CreateShowSpriteInSlot(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is ShowSpriteInSlot showSpriteNode)
            {
                if (!string.IsNullOrEmpty(nodeData.SpriteGuid))
                {
                    string assetPath = AssetDatabase.GUIDToAssetPath(nodeData.SpriteGuid);
                    if (!string.IsNullOrEmpty(assetPath))
                        showSpriteNode.CharacterSprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                }

                showSpriteNode.SelectedSlotIndex = Mathf.Clamp(nodeData.SlotIndex, 0, 3);

                // === ЗАГРУЗКА НОВЫХ ПОЛЕЙ ===
                showSpriteNode.Hue = nodeData.Hue;
                showSpriteNode.Saturation = nodeData.Saturation;
                showSpriteNode.Brightness = nodeData.Brightness;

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

        // String Nodes
        foreach (var nodeData in containerCache.CharacterStringConditionNodeDatas)
        {
            var tempNode = NodeFactory.CreateCharacterStringConditionNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is CharacterStringConditionNode n)
            {
                n.CharacterAsset = CharacterManager.Instance?.GetCharacter(nodeData.CharacterName);
                n.SelectedVariable = nodeData.SelectedVariable;
                n.Comparison = nodeData.Comparison;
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
                n.CharacterAsset = CharacterManager.Instance?.GetCharacter(nodeData.CharacterName);
                n.SelectedVariable = nodeData.SelectedVariable;
                n.Operator = nodeData.Operator;
                n.Value = nodeData.Value;
                n.UpdateUIFromData();
            }
            targetGraphView.AddElement(tempNode);
        }
        // Float Nodes
        foreach (var nodeData in containerCache.CharacterFloatConditionNodeDatas)
        {
            var tempNode = NodeFactory.CreateCharacterFloatConditionNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is CharacterFloatConditionNode n)
            {
                n.CharacterAsset = CharacterManager.Instance?.GetCharacter(nodeData.CharacterName);
                n.SelectedVariable = nodeData.SelectedVariable;
                n.Comparison = nodeData.Comparison;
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
                n.CharacterAsset = CharacterManager.Instance?.GetCharacter(nodeData.CharacterName);
                n.SelectedVariable = nodeData.SelectedVariable;
                n.Operator = nodeData.Operator;
                n.Value = nodeData.Value;
                n.UpdateUIFromData();
            }
            targetGraphView.AddElement(tempNode);
        }
        // Bool Nodes
        foreach (var nodeData in containerCache.CharacterBoolConditionNodeDatas)
        {
            var tempNode = NodeFactory.CreateCharacterBoolConditionNode(nodeData.Position);
            tempNode.GUID = nodeData.Guid;
            if (tempNode is CharacterBoolConditionNode n)
            {
                n.CharacterAsset = CharacterManager.Instance?.GetCharacter(nodeData.CharacterName);
                n.SelectedVariable = nodeData.SelectedVariable;
                n.Comparison = nodeData.Comparison;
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
                n.CharacterAsset = CharacterManager.Instance?.GetCharacter(nodeData.CharacterName);
                n.SelectedVariable = nodeData.SelectedVariable;
                n.Operator = nodeData.Operator;
                n.UpdateUIFromData();
            }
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
            }
            targetGraphView.AddElement(tempNode);
        }
    }

    /// <summary>
    /// Восстановление связей между узлами
    /// </summary>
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
                    // Определяем outputPort в зависимости от типа узла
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
                    {
                        outputPort = optionNode.outputContainer[0].Q<Port>();
                    }
                    else if (nodeList[i] is EntryNode entryNode)
                    {
                        outputPort = entryNode.outputContainer[0].Q<Port>();
                    }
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
                        {
                            Debug.LogWarning($"Port '{connection.PortName}' not found on condition node {nodeList[i].GUID}");
                        }
                    }
                    else if (nodeList[i] is CharacterIntConditionNode charIntCondNode)
                    {
                        foreach (var port in charIntCondNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = charIntCondNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            charIntCondNode.outputContainer.Add(outputPort);
                            charIntCondNode.RefreshPorts();
                            charIntCondNode.RefreshExpandedState();
                        }
                    }
                    // === Character String Condition Node ===
                    else if (nodeList[i] is CharacterStringConditionNode charStringCondNode)
                    {
                        foreach (var port in charStringCondNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = charStringCondNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            charStringCondNode.outputContainer.Add(outputPort);
                            charStringCondNode.RefreshPorts();
                            charStringCondNode.RefreshExpandedState();
                        }
                    }
                    // === Character Float Condition Node ===
                    else if (nodeList[i] is CharacterFloatConditionNode charFloatCondNode)
                    {
                        foreach (var port in charFloatCondNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = charFloatCondNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            charFloatCondNode.outputContainer.Add(outputPort);
                            charFloatCondNode.RefreshPorts();
                            charFloatCondNode.RefreshExpandedState();
                        }
                    }
                    // === Character Bool Condition Node ===
                    else if (nodeList[i] is CharacterBoolConditionNode charBoolCondNode)
                    {
                        foreach (var port in charBoolCondNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = charBoolCondNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            charBoolCondNode.outputContainer.Add(outputPort);
                            charBoolCondNode.RefreshPorts();
                            charBoolCondNode.RefreshExpandedState();
                        }
                    }
                    // === Character Modify String Node ===
                    else if (nodeList[i] is CharacterModifyStringNode charModStringNode)
                    {
                        foreach (var port in charModStringNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = charModStringNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            charModStringNode.outputContainer.Add(outputPort);
                            charModStringNode.RefreshPorts();
                            charModStringNode.RefreshExpandedState();
                        }
                    }
                    // === Character Modify Float Node ===
                    else if (nodeList[i] is CharacterModifyFloatNode charModFloatNode)
                    {
                        foreach (var port in charModFloatNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = charModFloatNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            charModFloatNode.outputContainer.Add(outputPort);
                            charModFloatNode.RefreshPorts();
                            charModFloatNode.RefreshExpandedState();
                        }
                    }
                    // === Character Modify Bool Node ===
                    else if (nodeList[i] is CharacterModifyBoolNode charModBoolNode)
                    {
                        foreach (var port in charModBoolNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = charModBoolNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            charModBoolNode.outputContainer.Add(outputPort);
                            charModBoolNode.RefreshPorts();
                            charModBoolNode.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is TimerNode timerNode)
                    {
                        foreach (var port in timerNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = timerNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            timerNode.outputContainer.Add(outputPort);
                            timerNode.RefreshPorts();
                            timerNode.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is PauseNode pauseNode)
                    {
                        foreach (var port in pauseNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = pauseNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            pauseNode.outputContainer.Add(outputPort);
                            pauseNode.RefreshPorts();
                            pauseNode.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is RandomBranchNode randomBranchNode)
                    {
                        foreach (var port in randomBranchNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = randomBranchNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            randomBranchNode.outputContainer.Add(outputPort);
                            randomBranchNode.RefreshPorts();
                            randomBranchNode.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is ModifyIntNode modifyNode)
                    {
                        outputPort = modifyNode.outputContainer[0].Q<Port>();
                    }
                    else if (nodeList[i] is CharacterModifyIntNode charModifyNode)
                    {
                        foreach (var port in charModifyNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = charModifyNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            charModifyNode.outputContainer.Add(outputPort);
                            charModifyNode.RefreshPorts();
                            charModifyNode.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is EndNode endNode)
                    {
                        outputPort = endNode.outputContainer[0].Q<Port>();
                    }
                    else if (nodeList[i] is DebugLogNode debugLogNode)
                    {
                        foreach (var port in debugLogNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = debugLogNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            debugLogNode.outputContainer.Add(outputPort);
                            debugLogNode.RefreshPorts();
                            debugLogNode.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is DebugWarningNode debugWarningNode)
                    {
                        foreach (var port in debugWarningNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = debugWarningNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            debugWarningNode.outputContainer.Add(outputPort);
                            debugWarningNode.RefreshPorts();
                            debugWarningNode.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is DebugErrorNode debugErrorNode)
                    {
                        foreach (var port in debugErrorNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = debugErrorNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            debugErrorNode.outputContainer.Add(outputPort);
                            debugErrorNode.RefreshPorts();
                            debugErrorNode.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is EventNode eventNode)
                    {
                        outputPort = eventNode.outputContainer[0].Q<Port>();
                    }
                    else if (nodeList[i] is WireNode wireNode)
                    {
                        foreach (var port in wireNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = wireNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            wireNode.outputContainer.Add(outputPort);
                            wireNode.RefreshPorts();
                            wireNode.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is CharacterButtonPressNode charButtonPressNode)
                    {
                        foreach (var port in charButtonPressNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = charButtonPressNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            charButtonPressNode.outputContainer.Add(outputPort);
                            charButtonPressNode.RefreshPorts();
                            charButtonPressNode.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is ChatSwitchNode chatSwitchNode)
                    {
                        foreach (var port in chatSwitchNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = chatSwitchNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = "Output";
                            chatSwitchNode.outputContainer.Add(outputPort);
                            chatSwitchNode.RefreshPorts();
                            chatSwitchNode.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is ChangeChatIconNode changeChatIconNode)
                    {
                        foreach (var port in changeChatIconNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = changeChatIconNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = "Next";
                            changeChatIconNode.outputContainer.Add(outputPort);
                            changeChatIconNode.RefreshPorts();
                            changeChatIconNode.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is ChangeChatNameNode changeChatNameNode)
                    {
                        foreach (var port in changeChatNameNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = changeChatNameNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = "Next";
                            changeChatNameNode.outputContainer.Add(outputPort);
                            changeChatNameNode.RefreshPorts();
                            changeChatNameNode.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is SubDialogueNode subDialogueNode)
                    {
                        foreach (var port in subDialogueNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = subDialogueNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                            outputPort.portName = connection.PortName;
                            subDialogueNode.outputContainer.Add(outputPort);
                            subDialogueNode.RefreshPorts();
                            subDialogueNode.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is ShowSpriteInSlot showSpriteInSlot)
                    {
                        foreach (var port in showSpriteInSlot.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = showSpriteInSlot.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(float));
                            outputPort.portName = "Next";
                            showSpriteInSlot.outputContainer.Add(outputPort);
                            showSpriteInSlot.RefreshPorts();
                            showSpriteInSlot.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is SetBackgroundNode setBackgroundNode)
                    {
                        foreach (var port in setBackgroundNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = setBackgroundNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(float));
                            outputPort.portName = "Next";
                            setBackgroundNode.outputContainer.Add(outputPort);
                            setBackgroundNode.RefreshPorts();
                            setBackgroundNode.RefreshExpandedState();
                        }
                    }
                    else if (nodeList[i] is ClearBackgroundNode clearBackgroundNode)
                    {
                        foreach (var port in clearBackgroundNode.outputContainer.Children())
                        {
                            if (port is Port portElement && portElement.portName == connection.PortName)
                            {
                                outputPort = portElement;
                                break;
                            }
                        }
                        if (outputPort == null)
                        {
                            outputPort = clearBackgroundNode.InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(float));
                            outputPort.portName = "Next";
                            clearBackgroundNode.outputContainer.Add(outputPort);
                            clearBackgroundNode.RefreshPorts();
                            clearBackgroundNode.RefreshExpandedState();
                        }
                    }
                    // Получаем inputPort у целевого узла
                    Port inputPort = null;
                    if (targetNode.inputContainer.childCount > 0)
                    {
                        inputPort = targetNode.inputContainer[0] as Port;
                    }
                    // Соединяем порты
                    if (outputPort != null && inputPort != null)
                    {
                        LinkNodes(outputPort, inputPort);
                    }
                    else
                    {
                        Debug.LogWarning($"Failed to connect {nodeList[i].GUID} -> {targetNodeGuid}. outputPort: {outputPort != null}, inputPort: {inputPort != null}");
                    }
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error connecting nodes: {e.Message}\n{e.StackTrace}");
        }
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

        // Загружаем Int свойства
        foreach (var prop in containerCache.IntExposedProperties)
        {
            var newProp = new IntExposedProperty
            {
                PropertyName = prop.PropertyName,
                IntValue = prop.IntValue,
                MinValue = prop.MinValue,
                MaxValue = prop.MaxValue
            };
            // Заменяем на существующий метод для добавления Int свойства
            targetGraphView.IntExposedProperties.Add(newProp);
            targetGraphView.AddIntPropertyToBlackBoard(newProp);
        }

        // Загружаем String свойства
        foreach (var prop in containerCache.StringExposedProperties)
        {
            var newProp = new StringExposedProperty
            {
                PropertyName = prop.PropertyName,
                StringValue = prop.StringValue
            };
            // Заменяем на существующий метод для добавления String свойства
            targetGraphView.StringExposedProperties.Add(newProp);
            targetGraphView.AddStringPropertyToBlackBoard(newProp);
        }

        // Принудительно обновляем все выпадающие списки после загрузки свойств
        var propertyNodes = targetGraphView.nodes.ToList().OfType<IPropertyNode>();
        foreach (var node in propertyNodes)
            node.RefreshPropertyDropdown();
    }

    /// <summary>
    /// Очистка текущего графа перед загрузкой
    /// </summary>
    private void ClearGraph()
    {
        // Удаляем все узлы кроме стартового
        foreach (var node in GetNodes().Where(node => !node.EntryPoint).ToList())
        {
            // Удаляем связанные связи
            var edgesToRemove = GetEdges().Where(x => x.input.node == node || x.output.node == node).ToList();
            foreach (var edge in edgesToRemove)
            {
                targetGraphView.RemoveElement(edge);
            }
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
        // Очищаем стеки отмены перед загрузкой
        targetGraphView.ClearUndoRedoStacks();
        containerCache = container;

        ClearGraph();
        CreateNodes();
        ConnectNodes();
        CreateExposedProperties();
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

    /// <summary>
    /// Сохраняет граф в существующий DialogueContainer
    /// </summary>
    public void SaveGraphToExistingContainer(DialogueContainer existingContainer)
    {
        if (existingContainer == null)
        {
            Debug.LogError("Cannot save to null container");
            return;
        }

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
        existingContainer.ChatSwitchNodeDatas.Clear();
        existingContainer.ChangeChatIconNodeDatas.Clear();
        existingContainer.ChangeChatNameNodeDatas.Clear();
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

        targetGraphView.ClearUndoRedoStacks();

        SaveNodes(existingContainer);
        SaveExposedProperties(existingContainer);

        EditorUtility.SetDirty(existingContainer);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }
}
