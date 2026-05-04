#if UNITY_EDITOR
using DialogueSystem;
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

public class RequestNode : BaseNode
{
    public DialogueAdvanceMode AdvanceMode = DialogueAdvanceMode.Manual;
    private DropdownField _modeDropdown;

    public override void Initialize(Vector2 position)
    {
        base.Initialize(position);
        title = "Request / Advance Mode";

        var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Single, typeof(float));
        inputPort.portName = "Input";
        inputContainer.Add(inputPort);

        var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
        outputPort.portName = "Next";
        outputContainer.Add(outputPort);

        var choices = Enum.GetNames(typeof(DialogueAdvanceMode));
        _modeDropdown = new DropdownField("Advance Mode", new List<string>(choices), AdvanceMode.ToString());
        _modeDropdown.RegisterValueChangedCallback(evt =>
        { if (Enum.TryParse(evt.newValue, out DialogueAdvanceMode mode))
                AdvanceMode = mode; });
        mainContainer.Add(_modeDropdown);

        RefreshExpandedState();
        RefreshPorts();

        capabilities |= Capabilities.Deletable;
    }

    public void UpdateUIFromData()
    {
        if (_modeDropdown != null)
            _modeDropdown.SetValueWithoutNotify(AdvanceMode.ToString());
    }

    [Serializable]
    private class RequestNodeSerializedData
    { public string AdvanceMode; }

    public override string SerializeNodeData()
    {
        var data = new RequestNodeSerializedData { AdvanceMode = AdvanceMode.ToString() };
        return JsonUtility.ToJson(data);
    }

    public override void DeserializeNodeData(string jsonData)
    {
        if (string.IsNullOrEmpty(jsonData)) return;

        var data = JsonUtility.FromJson<RequestNodeSerializedData>(jsonData);

        if (Enum.TryParse(data.AdvanceMode, out DialogueAdvanceMode mode))
            AdvanceMode = mode;

        UpdateUIFromData();
    }
}
#endif