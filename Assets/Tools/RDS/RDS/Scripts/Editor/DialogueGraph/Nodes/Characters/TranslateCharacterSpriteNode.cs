#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using DialogueSystem.Core;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    public class TranslateCharacterSpriteNode : BaseNode
    {
        public static INovelUiControllerWrapper Controller { get; set; } = new DefaultNovelUiControllerWrapper();

        private DropdownField _slotDropdown;
        private EnumField _modeField;
        private Slider _offsetSlider;
        private FloatField _durationField;
        private Button _previewButton;

        public int SlotIndex = 0;
        public TranslateMode Mode = TranslateMode.Absolute;
        public float Offset = 0.0f;
        public float Duration = 0.5f;

        private static readonly string[] SlotDisplayNames = { "[0] Slot 0", "[1] Slot 1", "[2] Slot 2", "[3] Slot 3", "[-1] Solo" };

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Translate Character";
            capabilities |= Capabilities.Deletable;

            var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(float));
            inputPort.portName = "Input";
            inputContainer.Add(inputPort);

            var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
            outputPort.portName = "Next";
            outputContainer.Add(outputPort);

            BuildInspectorUI();
            SetPosition(new Rect(position, new Vector2(280, 260)));
            RefreshExpandedState();
            RefreshPorts();
        }

        private void BuildInspectorUI()
        {
            _slotDropdown = new DropdownField("Slot", SlotDisplayNames.ToList(), SlotDisplayNames[0]);
            _slotDropdown.RegisterValueChangedCallback(evt => SlotIndex = Array.IndexOf(SlotDisplayNames, evt.newValue) - 1);
            mainContainer.Add(_slotDropdown);

            _modeField = new EnumField("Mode", Mode);
            _modeField.RegisterValueChangedCallback(evt => Mode = (TranslateMode)evt.newValue);
            mainContainer.Add(_modeField);

            _offsetSlider = new Slider("Offset", -1.0f, 1.0f) { value = Offset, showInputField = true };
            _offsetSlider.RegisterValueChangedCallback(evt =>
            {
                float rounded = Mathf.Round(evt.newValue * 10f) / 10f;
                Offset = Mathf.Clamp(rounded, -1.0f, 1.0f);
                _offsetSlider.SetValueWithoutNotify(Offset);
                MarkGraphDirty();
            });
            mainContainer.Add(_offsetSlider);

            _durationField = new FloatField("Duration (sec)") { value = Duration };
            _durationField.RegisterValueChangedCallback(evt =>
            {
                Duration = Mathf.Max(0.0f, evt.newValue);
                MarkGraphDirty();
            });
            mainContainer.Add(_durationField);

            _previewButton = new Button(ExecutePreview) { text = "▶ Preview Offset", style = { marginTop = 8 } };
            mainContainer.Add(_previewButton);

            UpdateUIFromData();
        }

        public void UpdateUIFromData()
        {
            if (_slotDropdown != null) _slotDropdown.SetValueWithoutNotify(SlotDisplayNames[SlotIndex + 1]);
            if (_modeField != null) _modeField.SetValueWithoutNotify(Mode);
            if (_offsetSlider != null) _offsetSlider.SetValueWithoutNotify(Offset);
            if (_durationField != null) _durationField.SetValueWithoutNotify(Duration);
        }

        private void ExecutePreview()
        {
            if (!Controller.IsControllerReady)
            {
                Debug.LogWarning("[TranslateCharacterSprite] Preview skipped: NovellUiController not found in scene.");
                return;
            }

            if (Mode == TranslateMode.Absolute)
                Controller.SetCharacterOffset(SlotIndex, Offset);
            else
                Controller.MoveCharacterBy(SlotIndex, Offset);
        }

        private void MarkGraphDirty() => GetFirstAncestorOfType<DialogueGraphView>()?.MarkUnsavedChangeWithoutFile();

        #region Serialization
        [Serializable]
        private class SerializedData
        {
            public int SlotIndex;
            public string Mode;
            public float Offset;
            public float Duration;
        }

        public override string SerializeNodeData()
        {
            var data = new SerializedData
            {
                SlotIndex = SlotIndex,
                Mode = Mode.ToString(),
                Offset = Offset,
                Duration = Duration
            };
            return JsonUtility.ToJson(data);
        }

        public override void DeserializeNodeData(string jsonData)
        {
            if (string.IsNullOrEmpty(jsonData)) return;

            var data = JsonUtility.FromJson<SerializedData>(jsonData);
            SlotIndex = Mathf.Clamp(data.SlotIndex, -1, 3);

            if (Enum.TryParse(data.Mode, out TranslateMode parsedMode)) Mode = parsedMode;

            Offset = Mathf.Round(data.Offset * 10f) / 10f;
            Duration = Mathf.Max(0f, data.Duration);
            UpdateUIFromData();
        }
        #endregion
    }
}
#endif