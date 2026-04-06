using DialogueSystem.Editor;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

public class CreateNodeCommand : GraphCommand
{
    private BaseNode node;
    private Vector2 position;
    private Type nodeType;
    private string guid;
    private List<Edge> createdEdges = new List<Edge>();

    public CreateNodeCommand(DialogueGraphView graphView, Type nodeType, Vector2 position)
        : base(graphView)
    {
        this.nodeType = nodeType;
        this.position = position;
        this.guid = Guid.NewGuid().ToString();
    }

    public override void Execute()
    {
        node = NodeFactory.CreateNode(nodeType, position);

        if (node == null)
        {
            Debug.LogError($"[CreateNodeCommand] Factory returned null for type: {nodeType.Name}. Check NodeFactory routing.");
            return;
        }

        node.GUID = guid;
        graphView.AddElement(node);
        TryApplyBaseCharacterToNode(node);
    }

    /// <summary>
    /// Применяет Base Character к узлу, если это узел с Character/Speaker и поле пусто
    /// </summary>
    private void TryApplyBaseCharacterToNode(BaseNode node)
    {
        // Debug: проверяем GUID
        if (string.IsNullOrEmpty(graphView.BaseCharacterGuid))
        {
            Debug.LogWarning($"[CreateNodeCommand] BaseCharacterGuid пустой для узла {node.GetType().Name}");
            return;
        }

        // Загружаем персонажа по GUID
        var character = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(graphView.BaseCharacterGuid);
        if (character == null)
        {
            Debug.LogWarning($"[CreateNodeCommand] Не удалось загрузить персонажа по GUID: {graphView.BaseCharacterGuid}");
            return;
        }

        bool wasApplied = false;

        // === ВАЖНО: Сначала ПРОВЕРЯЕМ КОНКРЕТНЫЕ ТИПЫ, потом базовые! ===

        // --- SpeechNodeText (наследуется от SpeechNode) ---
        if (node is SpeechNodeText speechTextNode && speechTextNode.Speaker == null)
        {
            speechTextNode.SetSpeaker(character);
            wasApplied = true;
            Debug.Log($"[BaseCharacter] Applied to SpeechNodeText: {character.name}");
        }
        // --- SpeechNodeImage (наследуется от SpeechNode) ---
        else if (node is SpeechNodeImage speechImageNode && speechImageNode.Speaker == null)
        {
            speechImageNode.SetSpeaker(character);
            wasApplied = true;
            Debug.Log($"[BaseCharacter] Applied to SpeechNodeImage: {character.name}");
        }
        // --- SpeechNodeRandText (наследуется от BaseNode) ---
        else if (node is SpeechNodeRandText speechRandNode && speechRandNode.Speaker == null)
        {
            speechRandNode.SetSpeaker(character);
            wasApplied = true;
            Debug.Log($"[BaseCharacter] Applied to SpeechNodeRandText: {character.name}");
        }
        // --- SpeechNodeAudio (наследуется от SpeechNode) ---
        else if (node is SpeechNodeAudio speechAudioNode && speechAudioNode.Speaker == null)
        {
            speechAudioNode.SetSpeaker(character);
            wasApplied = true;
            Debug.Log($"[BaseCharacter] Applied to SpeechNodeAudio: {character.name}");
        }
        // --- SpeechNode (базовый тип - проверяем ПОСЛЕДНИМ!) ---
        else if (node is SpeechNode speechNode && speechNode.Speaker == null)
        {
            speechNode.SetSpeaker(character);
            wasApplied = true;
            Debug.Log($"[BaseCharacter] Applied to SpeechNode: {character.name}");
        }

        // --- Character узлы с полем CharacterAsset ---
        else if (node is CharacterIntConditionNode charIntCond && charIntCond.CharacterAsset == null)
        {
            charIntCond.CharacterAsset = character;
            charIntCond.UpdateUIFromData();
            wasApplied = true;
        }
        else if (node is CharacterModifyIntNode charModifyInt && charModifyInt.CharacterAsset == null)
        {
            charModifyInt.CharacterAsset = character;
            charModifyInt.UpdateUIFromData();
            wasApplied = true;
        }
        else if (node is CharacterStringConditionNode charStringCond && charStringCond.CharacterAsset == null)
        {
            charStringCond.CharacterAsset = character;
            charStringCond.UpdateUIFromData();
            wasApplied = true;
        }
        else if (node is CharacterModifyStringNode charModifyString && charModifyString.CharacterAsset == null)
        {
            charModifyString.CharacterAsset = character;
            charModifyString.UpdateUIFromData();
            wasApplied = true;
        }
        else if (node is CharacterFloatConditionNode charFloatCond && charFloatCond.CharacterAsset == null)
        {
            charFloatCond.CharacterAsset = character;
            charFloatCond.UpdateUIFromData();
            wasApplied = true;
        }
        else if (node is CharacterModifyFloatNode charModifyFloat && charModifyFloat.CharacterAsset == null)
        {
            charModifyFloat.CharacterAsset = character;
            charModifyFloat.UpdateUIFromData();
            wasApplied = true;
        }
        else if (node is CharacterBoolConditionNode charBoolCond && charBoolCond.CharacterAsset == null)
        {
            charBoolCond.CharacterAsset = character;
            charBoolCond.UpdateUIFromData();
            wasApplied = true;
        }
        else if (node is CharacterModifyBoolNode charModifyBool && charModifyBool.CharacterAsset == null)
        {
            charModifyBool.CharacterAsset = character;
            charModifyBool.UpdateUIFromData();
            wasApplied = true;
        }
        else if (node is CharacterButtonPressNode charButtonPress && charButtonPress.CharacterAsset == null)
        {
            charButtonPress.CharacterAsset = character;
            if (charButtonPress.characterField != null)
                charButtonPress.characterField.SetValueWithoutNotify(character);
            wasApplied = true;
        }

        if (wasApplied)
        {
            graphView.MarkUnsavedChangeWithoutFile();
            Debug.Log($"[BaseCharacter] Successfully applied '{character.name}' to {node.GetType().Name}");
        }
    }

    public override void Undo()
    {
        if (node != null && node.parent != null)
        {
            createdEdges = graphView.edges
                .Where(e => e.input.node == node || e.output.node == node)
                .ToList();
            foreach (var edge in createdEdges.ToList())
            {
                graphView.RemoveElement(edge);
            }
            graphView.RemoveElement(node);
        }
    }
}