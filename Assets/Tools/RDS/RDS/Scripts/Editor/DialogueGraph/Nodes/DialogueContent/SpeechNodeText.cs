using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;
using UnityEditor.UIElements;

public class SpeechNodeText : SpeechNode
{
    private Label _previewLabel;
    private Button _editButton;
    private float _lastHeight = -1f;
    private int _resizeFrameId = -1;

    public override void Initialize(Vector2 position)
    {
        base.Initialize(position);
        title = "Speech (Text)";
        if (dialogueTextField != null)
        {
            mainContainer.Remove(dialogueTextField);
            dialogueTextField = null;
        }
        _previewLabel = new Label(DialogueText)
        {
            style = { whiteSpace = WhiteSpace.Normal, overflow = Overflow.Visible, flexGrow = 1, flexShrink = 0, alignSelf = Align.Stretch }
        };
        _previewLabel.AddToClassList("speech-text-preview");
        _editButton = new Button(OpenTextEditor) { text = "✎" };
        _editButton.style.position = Position.Absolute;
        _editButton.style.top = 2;
        _editButton.style.right = 2;
        _editButton.style.width = 24;
        _editButton.style.height = 20;
        _editButton.style.fontSize = 10;
        mainContainer.Add(_previewLabel);
        titleContainer.Add(_editButton);
        if (audioField != null)
        {
            mainContainer.Remove(audioField);
            audioField = null;
            AudioClip = null;
        }
        styleSheets.Add(RdsEditorAssetLoader.LoadStyleSheet("SpeechNodeText"));
        _previewLabel.RegisterCallback<GeometryChangedEvent>(OnPreviewLabelResized);
        SetupDoubleClickHandler();
    }

    private void SetupDoubleClickHandler()
    {
        this.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
        this.RegisterCallback<MouseMoveEvent>(OnMouseMove, TrickleDown.TrickleDown);
        if (_editButton != null)
            _editButton.AddToClassList("no-double-click");
    }

    private void OnPointerDown(PointerDownEvent evt)
    {
        if (evt.clickCount != 2) return;
        var target = evt.target as VisualElement;
        while (target != null)
        {
            if (target.ClassListContains("no-double-click"))
                return;
            target = target.parent;
        }
        OpenTextEditor();
        evt.StopPropagation();
    }

    private void OnMouseMove(MouseMoveEvent evt)
    {
        var target = evt.target as VisualElement;
        while (target != null)
        {
            if (target.ClassListContains("no-double-click"))
            {
                this.style.cursor = StyleKeyword.Auto;
                return;
            }
            target = target.parent;
        }
    }

    private void OnPreviewLabelResized(GeometryChangedEvent evt)
    {
        var contentHeight = _previewLabel.layout.height;
        var minHeight = 80f;
        var newHeight = Mathf.Max(minHeight, contentHeight + 60);

        if (Mathf.Approximately(_lastHeight, newHeight)) return;
        _lastHeight = newHeight;

        int currentFrame = Time.frameCount;
        if (_resizeFrameId != currentFrame)
        {
            _resizeFrameId = currentFrame;
            var rect = GetPosition();
            rect.height = newHeight;
            SetPosition(rect);
        }
    }

    private void OpenTextEditor()
    {
        var graphView = GetFirstAncestorOfType<DialogueGraphView>();
        if (graphView == null) return;
        graphView.OpenTextEditor(DialogueText, GUID, newText =>
        {
            DialogueText = newText;
            _previewLabel.text = DialogueText;
        });
    }

    public override void SetDialogueText(string text)
    {
        DialogueText = text ?? "";
        if (_previewLabel != null)
            _previewLabel.text = DialogueText;
    }

    [System.Serializable]
    private class SpeechNodeTextSerializedData
    {
        public string DialogueText;
        public string SpeakerGuid;
    }

    public override string SerializeNodeData()
    {
        string speakerGuid = string.Empty;
        if (Speaker != null)
            speakerGuid = AssetDatabaseHelper.GetAssetGuid(Speaker);
        var data = new SpeechNodeTextSerializedData { DialogueText = DialogueText, SpeakerGuid = speakerGuid };
        return JsonUtility.ToJson(data);
    }

    public override void DeserializeNodeData(string jsonData)
    {
        var data = JsonUtility.FromJson<SpeechNodeTextSerializedData>(jsonData);
        DialogueText = data.DialogueText;

        if (!string.IsNullOrEmpty(data.SpeakerGuid))
            Speaker = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(data.SpeakerGuid);

        _previewLabel.text = DialogueText;

        if (speakerField != null)
            speakerField.SetValueWithoutNotify(Speaker);

        UpdateSpeakerHighlight();
    }
}