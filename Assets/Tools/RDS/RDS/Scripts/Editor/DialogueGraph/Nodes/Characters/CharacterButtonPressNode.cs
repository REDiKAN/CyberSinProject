using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

public class CharacterButtonPressNode : BaseNode
{
    public bool RequireButtonPress = false;
    public Toggle buttonPressToggle;

    public override void Initialize(Vector2 position)
    {
        base.Initialize(position);
        title = "Button Press Setting";

        // Input port
        var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Single, typeof(float));
        inputPort.portName = "Input";
        inputContainer.Add(inputPort);

        // Output port
        var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
        outputPort.portName = "Output";
        outputContainer.Add(outputPort);

        buttonPressToggle = new Toggle("Require Button Press")
        {
            value = RequireButtonPress
        };
        buttonPressToggle.RegisterValueChangedCallback(evt =>
        {
            RequireButtonPress = evt.newValue;
        });
        mainContainer.Add(buttonPressToggle);

        RefreshExpandedState();
        RefreshPorts();
        capabilities |= Capabilities.Deletable;
    }

    [System.Serializable]
    private class CharacterButtonPressNodeSerializedData
    {
        public bool RequireButtonPress;
    }

    public override string SerializeNodeData()
    {
        var data = new CharacterButtonPressNodeSerializedData
        {
            RequireButtonPress = RequireButtonPress
        };
        return JsonUtility.ToJson(data);
    }

    public override void DeserializeNodeData(string jsonData)
    {
        var data = JsonUtility.FromJson<CharacterButtonPressNodeSerializedData>(jsonData);
        RequireButtonPress = data.RequireButtonPress;

        // Update UI
        if (buttonPressToggle != null)
        {
            buttonPressToggle.SetValueWithoutNotify(RequireButtonPress);
        }
    }
}