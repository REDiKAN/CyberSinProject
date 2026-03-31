using DialogueSystem.Editor;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

public class CreateNodeAndConnectionCommand : GraphCommand
{
    private Type _nodeType;
    private Vector2 _position;
    private Port _outputPort;
    private BaseNode _createdNode;
    private Edge _createdEdge;
    private string _newGuid;
    private List<Edge> _edgesToRemove = new List<Edge>();

    public CreateNodeAndConnectionCommand(DialogueGraphView graphView, Type nodeType, Vector2 position, Port outputPort)
        : base(graphView)
    {
        _nodeType = nodeType;
        _position = position;
        _outputPort = outputPort;
        _newGuid = Guid.NewGuid().ToString();
    }

    public override void Execute()
    {
        // === Логика удаления конфликтующих соединений (без изменений) ===
        bool isCreatingOptionNode = IsOptionNodeType(_nodeType);
        bool isCreatingSpeechNode = IsSpeechNodeType(_nodeType);

        var existingConnections = _outputPort.connections.ToList();

        if (_outputPort.capacity == Port.Capacity.Single)
        {
            _edgesToRemove.AddRange(existingConnections);
        }
        else
        {
            foreach (var edge in existingConnections)
            {
                var targetNode = edge.input?.node as BaseNode;
                if (targetNode == null) continue;

                bool isExistingOptionNode = IsOptionNode(targetNode);
                bool isExistingSpeechNode = IsSpeechNode(targetNode);

                if (isCreatingSpeechNode && isExistingOptionNode)
                    _edgesToRemove.Add(edge);
                else if (isCreatingOptionNode && isExistingSpeechNode)
                    _edgesToRemove.Add(edge);
                else if (isCreatingSpeechNode && isExistingSpeechNode)
                    _edgesToRemove.Add(edge);
            }
        }

        foreach (var edge in _edgesToRemove.Distinct().ToList())
        {
            if (edge != null)
            {
                _outputPort.Disconnect(edge);
                edge.input?.Disconnect(edge);
                if (edge.parent != null)
                    graphView.RemoveElement(edge);
            }
        }

        // === Создание узла ===
        _createdNode = NodeFactory.CreateNode(_nodeType, _position);
        if (_createdNode == null) return;

        _createdNode.GUID = _newGuid;
        graphView.AddElement(_createdNode);

        // === НОВОЕ: Авто-заполнение Base Character (как в CreateNodeCommand) ===
        TryApplyBaseCharacterToNode(_createdNode);

        // === Создание соединения ===
        if (_createdNode.inputContainer.childCount > 0)
        {
            Port inputPort = _createdNode.inputContainer[0] as Port;
            if (inputPort != null)
            {
                _createdEdge = new Edge { output = _outputPort, input = inputPort };
                _outputPort.Connect(_createdEdge);
                inputPort.Connect(_createdEdge);
                graphView.Add(_createdEdge);
            }
        }

        graphView.MarkUnsavedChangeWithoutFile();
    }

    /// <summary>
    /// Применяет Base Character к узлу, если это узел с Character/Speaker и поле пусто
    /// </summary>
    private void TryApplyBaseCharacterToNode(BaseNode node)
    {
        // Проверяем, выбран ли Base Character
        if (string.IsNullOrEmpty(graphView.BaseCharacterGuid))
            return;

        // Загружаем персонажа по GUID
        var character = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(graphView.BaseCharacterGuid);
        if (character == null)
            return;

        bool wasApplied = false;

        // === Узлы с полем Speaker (Сначала конкретные типы, потом базовые!) ===
        if (node is SpeechNodeText speechTextNode && speechTextNode.Speaker == null)
        {
            speechTextNode.SetSpeaker(character);
            wasApplied = true;
        }
        else if (node is SpeechNodeImage speechImageNode && speechImageNode.Speaker == null)
        {
            speechImageNode.SetSpeaker(character);
            wasApplied = true;
        }
        else if (node is SpeechNodeRandText speechRandNode && speechRandNode.Speaker == null)
        {
            speechRandNode.SetSpeaker(character);
            wasApplied = true;
        }
        else if (node is SpeechNodeAudio speechAudioNode && speechAudioNode.Speaker == null)
        {
            speechAudioNode.SetSpeaker(character);
            wasApplied = true;
        }
        else if (node is SpeechNode speechNode && speechNode.Speaker == null)
        {
            speechNode.SetSpeaker(character);
            wasApplied = true;
        }
        // === Узлы с полем CharacterAsset ===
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
            graphView.MarkUnsavedChangeWithoutFile();
    }

    public override void Undo()
    {
        // Удаление соединения
        if (_createdEdge != null && _createdEdge.parent != null)
        {
            _createdEdge.output?.Disconnect(_createdEdge);
            _createdEdge.input?.Disconnect(_createdEdge);
            graphView.RemoveElement(_createdEdge);
        }

        // Удаление узла
        if (_createdNode != null && _createdNode.parent != null)
        {
            var edgesToRemove = graphView.edges
                .Where(e => e.input.node == _createdNode || e.output.node == _createdNode)
                .ToList();

            foreach (var edge in edgesToRemove)
                graphView.RemoveElement(edge);

            graphView.RemoveElement(_createdNode);
        }

        // Восстановление удалённых соединений
        foreach (var edge in _edgesToRemove)
        {
            if (edge != null && edge.output != null && edge.input != null)
            {
                edge.output.Connect(edge);
                edge.input.Connect(edge);
                if (edge.parent == null)
                    graphView.Add(edge);
            }
        }

        graphView.MarkUnsavedChangeWithoutFile();
    }

    // === Вспомогательные методы (без изменений) ===
    private static bool IsSpeechNodeType(Type nodeType)
    {
        return nodeType == typeof(SpeechNode) ||
               nodeType == typeof(SpeechNodeText) ||
               nodeType == typeof(SpeechNodeAudio) ||
               nodeType == typeof(SpeechNodeImage) ||
               nodeType == typeof(SpeechNodeRandText);
    }

    private static bool IsOptionNodeType(Type nodeType)
    {
        return nodeType == typeof(OptionNode) ||
               nodeType == typeof(OptionNodeText) ||
               nodeType == typeof(OptionNodeAudio) ||
               nodeType == typeof(OptionNodeImage);
    }

    private static bool IsSpeechNode(BaseNode node)
    {
        return node is SpeechNode ||
               node is SpeechNodeText ||
               node is SpeechNodeAudio ||
               node is SpeechNodeImage ||
               node is SpeechNodeRandText;
    }

    private static bool IsOptionNode(BaseNode node)
    {
        return node is OptionNode ||
               node is OptionNodeText ||
               node is OptionNodeAudio ||
               node is OptionNodeImage;
    }
}