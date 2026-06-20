#if UNITY_EDITOR
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

public class SpeechNode : BaseNode
{
    public string DialogueText { get; set; }
    public AudioClip AudioClip { get; set; }
    public CharacterData Speaker;
    protected TextField dialogueTextField;
    protected ObjectField audioField;
    public ObjectField speakerField;
    private Label _warningIcon;

    public virtual void SyncFromUI()
    {
        Speaker = speakerField?.value as CharacterData ?? Speaker;
        AudioClip = audioField?.value as AudioClip ?? AudioClip;
    }
    public override void Initialize(Vector2 position)
    {
        base.Initialize(position);
        title = "Speech Node";
        DialogueText = string.Empty;
        var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(float));
        inputPort.portName = "Input";
        inputContainer.Add(inputPort);
        var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(float));
        outputPort.portName = "Next";
        outputContainer.Add(outputPort);
        dialogueTextField = new TextField("Dialogue Text:")
        {
            multiline = true
        };
        dialogueTextField.RegisterValueChangedCallback(evt => DialogueText = evt.newValue);
        dialogueTextField.SetValueWithoutNotify(DialogueText);
        mainContainer.Add(dialogueTextField);
        audioField = new ObjectField("Audio Clip")
        {
            objectType = typeof(AudioClip)
        };
        audioField.RegisterValueChangedCallback(evt => AudioClip = evt.newValue as AudioClip);
        mainContainer.Add(audioField);
        speakerField = new ObjectField("Speaker")
        {
            objectType = typeof(CharacterData)
        };
        speakerField.RegisterValueChangedCallback(evt =>
        {
            Speaker = evt.newValue as CharacterData;
            UpdateValidationState();
        });
        mainContainer.Add(speakerField);
        _warningIcon = new Label("⚠️")
        {
            tooltip = "Missing Speaker assignment",
            style =
        {
            color = new Color(1f, 0.666f, 0f),
            fontSize = 14f,
            position = Position.Absolute,
            right = 30f,
            top = 2f
        }
        };
        titleContainer.Add(_warningIcon);
        RefreshExpandedState();
        RefreshPorts();
        styleSheets.Add(RdsEditorAssetLoader.LoadStyleSheet("DefNode"));
        UpdateValidationState();
    }

    public void SetSpeaker(CharacterData speaker)
    {
        Speaker = speaker;
        if (speakerField != null)
        {
            speakerField.SetValueWithoutNotify(speaker);
        }
        UpdateValidationState();
    }

    public virtual void SetDialogueText(string text)
    {
        DialogueText = text;
        if (dialogueTextField != null)
        {
            dialogueTextField.SetValueWithoutNotify(text);
        }
    }

    public override string SerializeNodeData()
    {
        return null;
    }

    public override void DeserializeNodeData(string jsonData)
        => UpdateValidationState();

    protected void UpdateSpeakerHighlight()
        => UpdateValidationState();
    public void UpdateValidationState()
    {
        if (Speaker == null)
        {
            AddToClassList("node-missing-speaker");
            if (_warningIcon != null) _warningIcon.style.display = DisplayStyle.Flex;
        }
        else
        {
            RemoveFromClassList("node-missing-speaker");
            if (_warningIcon != null) _warningIcon.style.display = DisplayStyle.None;
        }
    }
}
#endif