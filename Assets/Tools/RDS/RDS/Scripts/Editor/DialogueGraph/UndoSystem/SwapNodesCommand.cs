using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using DialogueSystem.Editor;

public class SwapNodesCommand : GraphCommand
{
    private BaseNode _nodeA;
    private BaseNode _nodeB;
    private Rect _posA;
    private Rect _posB;

    private struct EdgeInfo
    {
        public Port SourcePort;
        public Port TargetPort;
        public int SourcePortIndex;
        public int TargetPortIndex;
        public Edge Edge;
    }

    private List<EdgeInfo> _originalEdges = new List<EdgeInfo>();
    private List<Edge> _createdEdges = new List<Edge>();

    public SwapNodesCommand(DialogueGraphView graphView, BaseNode nodeA, BaseNode nodeB) : base(graphView)
    {
        _nodeA = nodeA;
        _nodeB = nodeB;
        _posA = nodeA.GetPosition();
        _posB = nodeB.GetPosition();
    }

    public override void Execute()
    {
        var allEdges = graphView.edges.ToList();
        var edgesForA = allEdges.Where(e => e.output.node == _nodeA || e.input.node == _nodeA).ToList();
        var edgesForB = allEdges.Where(e => e.output.node == _nodeB || e.input.node == _nodeB).ToList();
        var allAffectedEdges = edgesForA.Union(edgesForB).Distinct().ToList();

        List<Port> inputPortsA = _nodeA.inputContainer.Children().OfType<Port>().ToList();
        List<Port> outputPortsA = _nodeA.outputContainer.Children().OfType<Port>().ToList();
        List<Port> inputPortsB = _nodeB.inputContainer.Children().OfType<Port>().ToList();
        List<Port> outputPortsB = _nodeB.outputContainer.Children().OfType<Port>().ToList();

        int incomingACount = edgesForA.Count(e => e.input.node == _nodeA);
        int outgoingACount = edgesForA.Count(e => e.output.node == _nodeA);
        int incomingBCount = edgesForB.Count(e => e.input.node == _nodeB);
        int outgoingBCount = edgesForB.Count(e => e.output.node == _nodeB);

        if (incomingACount > inputPortsB.Count || outgoingACount > outputPortsB.Count ||
            incomingBCount > inputPortsA.Count || outgoingBCount > outputPortsA.Count)
        {
            EditorUtility.DisplayDialog("Swap Failed",
                "Cannot swap nodes: incompatible number of connections.\n" +
                $"Node A has {incomingACount} incoming / {outgoingACount} outgoing connections.\n" +
                $"Node B has {incomingBCount} incoming / {outgoingBCount} outgoing connections.\n" +
                "The target node doesn't have enough ports.",
                "OK");
            return;
        }

        _originalEdges.Clear();
        foreach (var edge in allAffectedEdges)
        {
            bool isOutputA = edge.output.node == _nodeA;
            bool isInputA = edge.input.node == _nodeA;
            Port source = edge.output;
            Port target = edge.input;
            int srcIdx = -1, tgtIdx = -1;
            if (source.node == _nodeA || source.node == _nodeB)
            {
                var ports = source.node == _nodeA ? outputPortsA : outputPortsB;
                srcIdx = ports.IndexOf(source);
            }
            if (target.node == _nodeA || target.node == _nodeB)
            {
                var ports = target.node == _nodeA ? inputPortsA : inputPortsB;
                tgtIdx = ports.IndexOf(target);
            }
            _originalEdges.Add(new EdgeInfo
            {
                SourcePort = source,
                TargetPort = target,
                SourcePortIndex = srcIdx,
                TargetPortIndex = tgtIdx,
                Edge = edge
            });
        }

        foreach (var edgeInfo in _originalEdges)
        {
            if (edgeInfo.Edge.parent != null)
            {
                edgeInfo.SourcePort?.Disconnect(edgeInfo.Edge);
                edgeInfo.TargetPort?.Disconnect(edgeInfo.Edge);
                graphView.RemoveElement(edgeInfo.Edge);
            }
        }

        _createdEdges.Clear();
        foreach (var edgeInfo in _originalEdges)
        {
            bool sourceIsA = edgeInfo.SourcePort.node == _nodeA;
            bool sourceIsB = edgeInfo.SourcePort.node == _nodeB;
            bool targetIsA = edgeInfo.TargetPort.node == _nodeA;
            bool targetIsB = edgeInfo.TargetPort.node == _nodeB;

            Port newSource = null;
            Port newTarget = null;

            if (sourceIsA)
            {
                if (edgeInfo.SourcePortIndex >= 0 && edgeInfo.SourcePortIndex < outputPortsB.Count)
                    newSource = outputPortsB[edgeInfo.SourcePortIndex];
                else
                    newSource = outputPortsB.FirstOrDefault();
            }
            else if (sourceIsB)
            {
                if (edgeInfo.SourcePortIndex >= 0 && edgeInfo.SourcePortIndex < outputPortsA.Count)
                    newSource = outputPortsA[edgeInfo.SourcePortIndex];
                else
                    newSource = outputPortsA.FirstOrDefault();
            }
            else
                newSource = edgeInfo.SourcePort;

            if (targetIsA)
            {
                if (edgeInfo.TargetPortIndex >= 0 && edgeInfo.TargetPortIndex < inputPortsB.Count)
                    newTarget = inputPortsB[edgeInfo.TargetPortIndex];
                else
                    newTarget = inputPortsB.FirstOrDefault();
            }
            else if (targetIsB)
            {
                if (edgeInfo.TargetPortIndex >= 0 && edgeInfo.TargetPortIndex < inputPortsA.Count)
                    newTarget = inputPortsA[edgeInfo.TargetPortIndex];
                else
                    newTarget = inputPortsA.FirstOrDefault();
            }
            else
                newTarget = edgeInfo.TargetPort;

            if (newSource != null && newTarget != null)
            {
                var newEdge = new Edge { output = newSource, input = newTarget };
                newSource.Connect(newEdge);
                newTarget.Connect(newEdge);
                graphView.Add(newEdge);
                _createdEdges.Add(newEdge);
            }
        }

        _nodeA.SetPosition(_posB);
        _nodeB.SetPosition(_posA);

        _nodeA.RefreshPorts();
        _nodeB.RefreshPorts();
        foreach (var edge in _createdEdges)
        {
            if (edge.output?.node is BaseNode n) n.RefreshPorts();
            if (edge.input?.node is BaseNode n2) n2.RefreshPorts();
        }

        graphView.MarkUnsavedChangeWithoutFile();
    }

    public override void Undo()
    {
        foreach (var edge in _createdEdges.Where(e => e.parent != null).ToList())
        {
            edge.output?.Disconnect(edge);
            edge.input?.Disconnect(edge);
            graphView.RemoveElement(edge);
        }
        _createdEdges.Clear();

        foreach (var edgeInfo in _originalEdges)
        {
            if (edgeInfo.SourcePort != null && edgeInfo.TargetPort != null)
            {
                var restoredEdge = new Edge { output = edgeInfo.SourcePort, input = edgeInfo.TargetPort };
                edgeInfo.SourcePort.Connect(restoredEdge);
                edgeInfo.TargetPort.Connect(restoredEdge);
                graphView.Add(restoredEdge);
                _createdEdges.Add(restoredEdge);
            }
        }

        _nodeA.SetPosition(_posA);
        _nodeB.SetPosition(_posB);

        _nodeA.RefreshPorts();
        _nodeB.RefreshPorts();

        graphView.MarkUnsavedChangeWithoutFile();
    }
}