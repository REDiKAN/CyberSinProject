#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;
using System.Collections.Generic;
using DialogueSystem;

namespace DialogueSystem.Editor
{
    public class SpeechMessageNode : SpeechNode
    {
        public string SelectedAvatarName = string.Empty;

        private Label _previewLabel;
        private Button _editButton;
        private DropdownField _avatarDropdown;
        private float _lastHeight = -1f;
        private int _resizeFrameId = -1;

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Speech Message (Text)";

            if (dialogueTextField != null)
            {
                mainContainer.Remove(dialogueTextField);
                dialogueTextField = null;
            }
            if (audioField != null)
            {
                mainContainer.Remove(audioField);
                audioField = null;
                AudioClip = null;
            }

            DialogueSettingsData settings = null;
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:DialogueSettingsData");
            if (guids.Length > 0)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                settings = UnityEditor.AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(path);
            }
            bool limitWidth = settings?.UI.LimitSpeechNodeWidth ?? true;

            _previewLabel = new Label(DialogueText)
            {
                style =
                {
                    whiteSpace = WhiteSpace.Normal,
                    overflow = Overflow.Visible,
                    flexGrow = 1,
                    flexShrink = 0,
                    alignSelf = Align.Stretch
                }
            };

            if (limitWidth)
            {
                _previewLabel.style.maxWidth = 230f;
            }
            _previewLabel.AddToClassList("speech-text-preview");

            _editButton = new Button(OpenTextEditor) { text = "✎" };
            _editButton.style.position = Position.Absolute;
            _editButton.style.top = 2;
            _editButton.style.right = 2;
            _editButton.style.width = 24;
            _editButton.style.height = 20;
            _editButton.style.fontSize = 10;

            _avatarDropdown = new DropdownField("Avatar Variation");
            _avatarDropdown.RegisterValueChangedCallback(evt => SelectedAvatarName = evt.newValue);

            mainContainer.Add(_previewLabel);
            titleContainer.Add(_editButton);
            mainContainer.Add(_avatarDropdown);

            mainContainer.style.borderTopWidth = 1.5f;
            mainContainer.style.borderTopColor = new StyleColor(new Color(0.54f, 0.17f, 0.89f));
            mainContainer.style.borderBottomWidth = 1.5f;
            mainContainer.style.borderBottomColor = new StyleColor(new Color(0.54f, 0.17f, 0.89f));
            mainContainer.style.borderLeftWidth = 1.5f;
            mainContainer.style.borderLeftColor = new StyleColor(new Color(0.54f, 0.17f, 0.89f));
            mainContainer.style.borderRightWidth = 1.5f;
            mainContainer.style.borderRightColor = new StyleColor(new Color(0.54f, 0.17f, 0.89f));
            mainContainer.style.borderTopLeftRadius = 4f;
            mainContainer.style.borderTopRightRadius = 4f;
            mainContainer.style.borderBottomLeftRadius = 4f;
            mainContainer.style.borderBottomRightRadius = 4f;

            _previewLabel.RegisterCallback<GeometryChangedEvent>(OnPreviewLabelResized);
            SetupDoubleClickHandler();

            speakerField.RegisterValueChangedCallback(evt =>
            {
                Speaker = evt.newValue as CharacterData;
                UpdateSpeakerHighlight();
                UpdateAvatarDropdown();
            });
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
                if (_previewLabel != null) _previewLabel.text = DialogueText;
            });
        }

        public void UpdateAvatarDropdown()
        {
            var choices = new List<string> { "Default (System Fallback)" };
            if (Speaker != null && Speaker.AvatarVariations != null)
            {
                foreach (var variation in Speaker.AvatarVariations)
                {
                    if (!string.IsNullOrEmpty(variation.Name))
                    {
                        choices.Add(variation.Name);
                    }
                }
            }
            _avatarDropdown.choices = choices;
            if (!string.IsNullOrEmpty(SelectedAvatarName) && choices.Contains(SelectedAvatarName))
            {
                _avatarDropdown.value = SelectedAvatarName;
            }
            else
            {
                _avatarDropdown.value = choices[0];
                SelectedAvatarName = string.Empty;
            }
        }

        public override void SetDialogueText(string text)
        {
            DialogueText = text ?? "";
            if (_previewLabel != null) _previewLabel.text = DialogueText;
        }

        public override string SerializeNodeData()
        {
            string speakerGuid = string.Empty;
            if (Speaker != null)
                speakerGuid = AssetDatabaseHelper.GetAssetGuid(Speaker);

            var data = new SerializedMessageData
            {
                DialogueText = DialogueText,
                SpeakerGuid = speakerGuid,
                SelectedAvatarName = SelectedAvatarName
            };
            return JsonUtility.ToJson(data);
        }

        public override void DeserializeNodeData(string jsonData)
        {
            var data = JsonUtility.FromJson<SerializedMessageData>(jsonData);
            DialogueText = data.DialogueText;
            SelectedAvatarName = data.SelectedAvatarName;
            if (!string.IsNullOrEmpty(data.SpeakerGuid))
                Speaker = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(data.SpeakerGuid);

            if (_previewLabel != null) _previewLabel.text = DialogueText;
            if (speakerField != null) speakerField.SetValueWithoutNotify(Speaker);
            UpdateAvatarDropdown();
        }

        [System.Serializable]
        private class SerializedMessageData
        {
            public string DialogueText;
            public string SpeakerGuid;
            public string SelectedAvatarName;
        }
    }
}
#endif