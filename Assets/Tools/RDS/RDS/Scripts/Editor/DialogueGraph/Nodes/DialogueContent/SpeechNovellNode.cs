#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;

namespace DialogueSystem.Editor
{
    public class SpeechNovellNode : SpeechNode
    {
        private Label _previewLabel;
        private Button _editButton;
        private Toggle _focusToggle;

        private Slider _heightScaleSlider;
        private FloatField _heightScaleField;
        private Button _copyHeightBtn;
        private Button _pasteHeightBtn;
        internal float _heightScale = 1f;

        public bool FocusOnSpeaker { get; internal set; }

        private float _lastHeight = -1f;
        private int _resizeFrameId = -1;

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Speech Novell (Text)";

            if (dialogueTextField != null) { mainContainer.Remove(dialogueTextField); dialogueTextField = null; }
            if (audioField != null) { mainContainer.Remove(audioField); audioField = null; AudioClip = null; }

            DialogueSettingsData settings = LoadDialogueSettings();
            bool limitWidth = settings?.UI.LimitSpeechNodeWidth ?? true;

            _previewLabel = new Label(DialogueText)
            { style = { whiteSpace = WhiteSpace.Normal, overflow = Overflow.Visible, flexGrow = 1, flexShrink = 0, alignSelf = Align.Stretch } };
            if (limitWidth) _previewLabel.style.maxWidth = 230f;
            _previewLabel.AddToClassList("speech-text-preview");

            _editButton = new Button(OpenTextEditor) { text = "✎" };
            _editButton.style.position = Position.Absolute;
            _editButton.style.top = 2; _editButton.style.right = 2;
            _editButton.style.width = 24; _editButton.style.height = 20; _editButton.style.fontSize = 10;

            mainContainer.Add(_previewLabel);
            titleContainer.Add(_editButton);

            _focusToggle = new Toggle("Focus on speaker")
            {
                value = FocusOnSpeaker,
                style = { marginTop = 8, marginBottom = 4 }
            };
            _focusToggle.RegisterValueChangedCallback(evt =>
            {
                FocusOnSpeaker = evt.newValue;
                MarkGraphDirty();
            });
            mainContainer.Add(_focusToggle);

            if (speakerField != null)
            {
                speakerField.RegisterValueChangedCallback(evt =>
                {
                    var character = evt.newValue as CharacterData;

                    if (character != null) FocusOnSpeaker = character.FocusOnSpeakerByDefault;
                    else FocusOnSpeaker = false;

                    UpdateFocusToggleState();
                });
            }

            ApplyBorderStyles();

            mainContainer.Add(_focusToggle);
            _previewLabel.RegisterCallback<GeometryChangedEvent>(OnPreviewLabelResized);
            SetupDoubleClickHandler();

            var heightRow = new VisualElement
            {
                style = { flexDirection = FlexDirection.Row, marginTop = 6, marginBottom = 4, alignItems = Align.Center }
            };

            _heightScaleSlider = new Slider(0f, 1f) { value = _heightScale, style = { flexGrow = 1, marginRight = 4 } };
            _heightScaleField = new FloatField { value = _heightScale, style = { width = 50 } };

            _heightScaleSlider.RegisterValueChangedCallback(evt => {
                _heightScale = evt.newValue;
                _heightScaleField.SetValueWithoutNotify(_heightScale);
                MarkGraphDirty();
            });

            _heightScaleField.RegisterValueChangedCallback(evt => {
                _heightScale = Mathf.Clamp(evt.newValue, 0f, 1f);
                _heightScaleSlider.SetValueWithoutNotify(_heightScale);
                MarkGraphDirty();
            });

            _copyHeightBtn = new Button(() => GUIUtility.systemCopyBuffer = _heightScale.ToString("F2", System.Globalization.CultureInfo.InvariantCulture))
            {
                text = "📋",
                tooltip = "Копировать HeightScale",
                style = { width = 24, height = 20, marginLeft = 4 }
            };

            _pasteHeightBtn = new Button(() => {
                if (float.TryParse(GUIUtility.systemCopyBuffer, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float val))
                {
                    _heightScale = Mathf.Clamp(val, 0f, 1f);
                    _heightScaleSlider.SetValueWithoutNotify(_heightScale);
                    _heightScaleField.SetValueWithoutNotify(_heightScale);
                    MarkGraphDirty();
                }
            })
            {
                text = "📥",
                tooltip = "Вставить HeightScale",
                style = { width = 24, height = 20, marginLeft = 2 }
            };

            heightRow.Add(new Label("Height") { style = { width = 48, marginRight = 2, fontSize = 10 } });
            heightRow.Add(_heightScaleSlider);
            heightRow.Add(_heightScaleField);
            heightRow.Add(_copyHeightBtn);
            heightRow.Add(_pasteHeightBtn);
            mainContainer.Add(heightRow);
        }

        private void ApplyBorderStyles()
        {
            mainContainer.style.borderTopWidth = 1.5f;
            mainContainer.style.borderTopColor = new StyleColor(new Color(0.18f, 0.55f, 0.34f));
            mainContainer.style.borderBottomWidth = 1.5f;
            mainContainer.style.borderBottomColor = new StyleColor(new Color(0.18f, 0.55f, 0.34f));
            mainContainer.style.borderLeftWidth = 1.5f;
            mainContainer.style.borderLeftColor = new StyleColor(new Color(0.18f, 0.55f, 0.34f));
            mainContainer.style.borderRightWidth = 1.5f;
            mainContainer.style.borderRightColor = new StyleColor(new Color(0.18f, 0.55f, 0.34f));
            mainContainer.style.borderTopLeftRadius = 4f;
            mainContainer.style.borderTopRightRadius = 4f;
            mainContainer.style.borderBottomLeftRadius = 4f;
            mainContainer.style.borderBottomRightRadius = 4f;
        }

        public void UpdateFocusToggleState() => _focusToggle?.SetValueWithoutNotify(FocusOnSpeaker);

        private DialogueSettingsData LoadDialogueSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

        private void MarkGraphDirty() => GetFirstAncestorOfType<DialogueGraphView>()?.MarkUnsavedChangeWithoutFile();

        // ... [Остальные методы SetupDoubleClickHandler, OnPointerDown, OnMouseMove, OnPreviewLabelResized, OpenTextEditor оставляем без изменений или берем из предыдущего ответа] ...
        // Для краткости здесь опущены методы обработки кликов и ресайза, они стандартные.

        private void SetupDoubleClickHandler()
        {
            this.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            this.RegisterCallback<MouseMoveEvent>(OnMouseMove, TrickleDown.TrickleDown);
            if (_editButton != null) _editButton.AddToClassList("no-double-click");
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.clickCount != 2) return;
            var target = evt.target as VisualElement;
            while (target != null)
            {
                if (target.ClassListContains("no-double-click")) return;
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
                if (target.ClassListContains("no-double-click")) { this.style.cursor = StyleKeyword.Auto; return; }
                target = target.parent;
            }
        }

        public void ApplyCharacterSettings(CharacterData character)
        {
            if (character != null)
            {
                FocusOnSpeaker = character.FocusOnSpeakerByDefault;
                UpdateFocusToggleState();
            }
            else
            {
                FocusOnSpeaker = false;
                UpdateFocusToggleState();
            }
        }


        private void OnPreviewLabelResized(GeometryChangedEvent evt)
        {
            var contentHeight = _previewLabel.layout.height;
            var minHeight = 80f;
            var newHeight = Mathf.Max(minHeight, contentHeight + 60);
            if (Mathf.Approximately(_lastHeight, newHeight)) return;
            _lastHeight = newHeight;
            if (_resizeFrameId != Time.frameCount)
            {
                _resizeFrameId = Time.frameCount;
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

        public override void SetDialogueText(string text)
        {
            DialogueText = text ?? "";
            if (_previewLabel != null) _previewLabel.text = DialogueText;
        }

        #region Serialization
        [System.Serializable]
        private class SerializedNovellData
        {
            public string DialogueText;
            public string SpeakerGuid;
            public bool FocusOnSpeaker;
            public float HeightScale;
        }

        public override string SerializeNodeData()
        {
            string speakerGuid = Speaker != null ? AssetDatabaseHelper.GetAssetGuid(Speaker) : "";
            return JsonUtility.ToJson(new SerializedNovellData
            {
                DialogueText = DialogueText,
                SpeakerGuid = speakerGuid,
                FocusOnSpeaker = FocusOnSpeaker,
                HeightScale = _heightScale
            });
        }

        public override void DeserializeNodeData(string jsonData)
        {
            var data = JsonUtility.FromJson<SerializedNovellData>(jsonData);
            DialogueText = data.DialogueText;
            FocusOnSpeaker = data.FocusOnSpeaker;

            _heightScale = (data.HeightScale > 0f) ? Mathf.Clamp(data.HeightScale, 0f, 1f) : 1f;

            if (!string.IsNullOrEmpty(data.SpeakerGuid))
                Speaker = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(data.SpeakerGuid);

            if (_previewLabel != null) _previewLabel.text = DialogueText;
            if (speakerField != null) speakerField.SetValueWithoutNotify(Speaker);

            UpdateFocusToggleState();

            if (_heightScaleSlider != null) _heightScaleSlider.SetValueWithoutNotify(_heightScale);
            if (_heightScaleField != null) _heightScaleField.SetValueWithoutNotify(_heightScale);
        }

        public void SetHeightScale(float value)
        {
            _heightScale = value;

            if (_heightScaleSlider != null)
                _heightScaleSlider.SetValueWithoutNotify(value);

            if (_heightScaleField != null)
                _heightScaleField.SetValueWithoutNotify(value);
        }

        #endregion
    }
}
#endif