using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using DialogueSystem.Editor;

public class InsertNodeInBetweenCommand : GraphCommand
{
    private Edge _originalEdge;
    private Port _originalOutputPort;
    private Port _originalInputPort;
    private Type _nodeType;
    private Vector2 _position;
    private BaseNode _createdNode;
    private Edge _edgeToNewNode;
    private Edge _edgeFromNewNode;
    private string _newGuid;

    public InsertNodeInBetweenCommand(DialogueGraphView graphView, Edge edge, Type nodeType, Vector2 position)
        : base(graphView)
    {
        _originalEdge = edge;
        _originalOutputPort = edge.output;
        _originalInputPort = edge.input;
        _nodeType = nodeType;
        _position = position;
        _newGuid = Guid.NewGuid().ToString();
    }

    public override void Execute()
    {
        if (_originalEdge.parent != null)
        {
            _originalOutputPort?.Disconnect(_originalEdge);
            _originalInputPort?.Disconnect(_originalEdge);
            graphView.RemoveElement(_originalEdge);
        }

        _createdNode = NodeFactory.CreateNode(_nodeType, _position);

        if (_createdNode == null) return;

        _createdNode.GUID = _newGuid;
        graphView.AddElement(_createdNode);

        TryApplyBaseCharacter(_createdNode);

        Port inputPort = _createdNode.inputContainer.Children().OfType<Port>().FirstOrDefault(p => p.direction == Direction.Input);
        Port outputPort = _createdNode.outputContainer.Children().OfType<Port>().FirstOrDefault(p => p.direction == Direction.Output);

        if (inputPort == null || outputPort == null)
        {
            graphView.RemoveElement(_createdNode);
            RestoreOriginalEdge();

            return;
        }

        _edgeToNewNode = new Edge { output = _originalOutputPort, input = inputPort };
        _originalOutputPort.Connect(_edgeToNewNode);
        inputPort.Connect(_edgeToNewNode);
        graphView.Add(_edgeToNewNode);

        _edgeFromNewNode = new Edge { output = outputPort, input = _originalInputPort };
        outputPort.Connect(_edgeFromNewNode);
        _originalInputPort.Connect(_edgeFromNewNode);
        graphView.Add(_edgeFromNewNode);

        _createdNode.RefreshPorts();

        if (_originalOutputPort.node is BaseNode outNode) outNode.RefreshPorts();
        if (_originalInputPort.node is BaseNode inNode) inNode.RefreshPorts();

        graphView.MarkUnsavedChangeWithoutFile();
        graphView.ScrollToNode(_createdNode.GUID);
        graphView.ClearSelection();
        graphView.AddToSelection(_createdNode);
    }

    public override void Undo()
    {
        if (_edgeToNewNode != null && _edgeToNewNode.parent != null)
        {
            _edgeToNewNode.output?.Disconnect(_edgeToNewNode);
            _edgeToNewNode.input?.Disconnect(_edgeToNewNode);
            graphView.RemoveElement(_edgeToNewNode);
        }
        if (_edgeFromNewNode != null && _edgeFromNewNode.parent != null)
        {
            _edgeFromNewNode.output?.Disconnect(_edgeFromNewNode);
            _edgeFromNewNode.input?.Disconnect(_edgeFromNewNode);
            graphView.RemoveElement(_edgeFromNewNode);
        }

        if (_createdNode != null && _createdNode.parent != null)
        {
            var edgesToRemove = graphView.edges.Where(e => e.input.node == _createdNode || e.output.node == _createdNode).ToList();

            foreach (var e in edgesToRemove)
                graphView.RemoveElement(e);

            graphView.RemoveElement(_createdNode);
        }

        RestoreOriginalEdge();

        graphView.MarkUnsavedChangeWithoutFile();
    }

    private void RestoreOriginalEdge()
    {
        if (_originalOutputPort != null && _originalInputPort != null)
        {
            var newEdge = new Edge { output = _originalOutputPort, input = _originalInputPort };

            _originalOutputPort.Connect(newEdge);
            _originalInputPort.Connect(newEdge);
            graphView.Add(newEdge);

            if (_originalOutputPort.node is BaseNode outNode) outNode.RefreshPorts();
            if (_originalInputPort.node is BaseNode inNode) inNode.RefreshPorts();
        }
    }

    private void TryApplyBaseCharacter(BaseNode node)
    {
        if (string.IsNullOrEmpty(graphView.BaseCharacterGuid)) 
            return;

        var character = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(graphView.BaseCharacterGuid);

        if (character == null) 
            return;

        if (node is SpeechNode speechNode && speechNode.Speaker == null)
            speechNode.SetSpeaker(character);

        else if (node is CharacterIntConditionNode charInt && charInt.CharacterAsset == null)
        {
            charInt.CharacterAsset = character;
            charInt.UpdateUIFromData();
        }
    }
}