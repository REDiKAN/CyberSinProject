#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;
using DialogueSystem;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// Узел диалога для режима Novel UI.
    /// Содержит превью текста, кнопку редактирования, поле спикера и флаг фокуса на спикере.
    /// </summary>
    public class SpeechNovellNode : SpeechNode
    {
        private Label _previewLabel;
        private Button _editButton;
        private Toggle _focusToggle;

        /// <summary>
        /// Флаг фокуса на спикере для текущего узла.
        /// Сериализуется в JSON и передается в Runtime для вызова NovellUiController.FocusOnCharacter().
        /// </summary>
        public bool FocusOnSpeaker { get; internal set; }

        private float _lastHeight = -1f;
        private int _resizeFrameId = -1;

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Speech Novell (Text)";

            // Удаляем базовые поля, так как используем кастомное превью
            if (dialogueTextField != null) { mainContainer.Remove(dialogueTextField); dialogueTextField = null; }
            if (audioField != null) { mainContainer.Remove(audioField); audioField = null; AudioClip = null; }

            if (speakerField != null)
            {
                speakerField.RegisterValueChangedCallback(evt =>
                {
                    var character = evt.newValue as CharacterData;

                    FocusOnSpeaker = character != null ? character.FocusOnSpeakerByDefault : false;
                    UpdateFocusToggleState();
                });
            }

            // Загрузка настроек ширины превью
            DialogueSettingsData settings = LoadDialogueSettings();
            bool limitWidth = settings?.UI.LimitSpeechNodeWidth ?? true;

            // === PREVIEW LABEL ===
            _previewLabel = new Label(DialogueText)
            {
                style = { whiteSpace = WhiteSpace.Normal, overflow = Overflow.Visible, flexGrow = 1, flexShrink = 0, alignSelf = Align.Stretch }
            };
            if (limitWidth) _previewLabel.style.maxWidth = 230f;
            _previewLabel.AddToClassList("speech-text-preview");

            // === EDIT BUTTON ===
            _editButton = new Button(OpenTextEditor) { text = "✎" };
            _editButton.style.position = Position.Absolute;
            _editButton.style.top = 2; _editButton.style.right = 2;
            _editButton.style.width = 24; _editButton.style.height = 20; _editButton.style.fontSize = 10;

            mainContainer.Add(_previewLabel);
            titleContainer.Add(_editButton);

            // === NEW: TOGGLE "Focus on speaker" ===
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

            // === SYNC WITH CHARACTER DATA ===
            // При смене персонажа автоматически подтягиваем его настройку FocusOnSpeakerByDefault
            if (speakerField != null)
            {
                speakerField.RegisterValueChangedCallback(evt =>
                {
                    var character = evt.newValue as CharacterData;
                    FocusOnSpeaker = character != null ? character.FocusOnSpeakerByDefault : false;
                    UpdateFocusToggleState();
                });
            }

            // === VISUAL STYLES (Green border for Novell) ===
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

            // === CALLBACKS ===
            _previewLabel.RegisterCallback<GeometryChangedEvent>(OnPreviewLabelResized);
            SetupDoubleClickHandler();
        }

        /// <summary>
        /// Обновляет состояние Toggle без вызова ValueChangedCallback.
        /// Вызывается при десериализации графа или смене персонажа.
        /// </summary>
        public void UpdateFocusToggleState() => _focusToggle?.SetValueWithoutNotify(FocusOnSpeaker);

        private void MarkGraphDirty() => GetFirstAncestorOfType<DialogueGraphView>()?.MarkUnsavedChangeWithoutFile();

        private DialogueSettingsData LoadDialogueSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
            return guids.Length > 0 ? AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(AssetDatabase.GUIDToAssetPath(guids[0])) : null;
        }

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
        }

        public override string SerializeNodeData()
        {
            string speakerGuid = string.Empty;
            if (Speaker != null) speakerGuid = AssetDatabaseHelper.GetAssetGuid(Speaker);

            return JsonUtility.ToJson(new SerializedNovellData
            {
                DialogueText = DialogueText,
                SpeakerGuid = speakerGuid,
                FocusOnSpeaker = FocusOnSpeaker
            });
        }

        public override void DeserializeNodeData(string jsonData)
        {
            var data = JsonUtility.FromJson<SerializedNovellData>(jsonData);
            DialogueText = data.DialogueText;
            FocusOnSpeaker = data.FocusOnSpeaker;

            if (!string.IsNullOrEmpty(data.SpeakerGuid))
                Speaker = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(data.SpeakerGuid);

            if (_previewLabel != null) _previewLabel.text = DialogueText;
            if (speakerField != null) speakerField.SetValueWithoutNotify(Speaker);

            UpdateFocusToggleState();
        }
        #endregion
    }
}
#endif