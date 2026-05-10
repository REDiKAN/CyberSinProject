#if UNITY_EDITOR

using System;
using System.Linq;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using DialogueSystem;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// Ќода дл€ удалени€ спрайта персонажа из указанного слота Novel UI.
    /// јналог ClearBackgroundNode дл€ персонажей.
    /// </summary>
    public class RemoveSpriteFromSlot : BaseNode
    {
        public RemoveSpriteMode RemoveMode = RemoveSpriteMode.SpecificSlot;
        public int SlotIndex = 0;

        private EnumField _modeDropdown;
        private DropdownField _slotDropdown;
        private Label _apiLabel;

        private static readonly string[] SlotDisplayNames = { "[0] SlotLeftFar", "[1] SlotLeftNear", "[2] SlotRightNear", "[3] SlotRightFar" };

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Remove Sprite From Slot";

            var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(float));
            inputPort.portName = "Input";
            inputContainer.Add(inputPort);

            var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(float));
            outputPort.portName = "Next";
            outputContainer.Add(outputPort);

            BuildUI();
            SetPosition(new Rect(position, new Vector2(260, 160)));
            RefreshExpandedState();
            RefreshPorts();
            capabilities |= Capabilities.Deletable;
        }

        private void BuildUI()
        {
            _modeDropdown = new EnumField("Remove Mode", RemoveMode);
            _modeDropdown.RegisterValueChangedCallback(evt =>
            {
                RemoveMode = (RemoveSpriteMode)evt.newValue;
                UpdateSlotVisibility();
                UpdateApiLabel();
                MarkGraphDirty();
            });
            mainContainer.Add(_modeDropdown);

            _slotDropdown = new DropdownField("Slot")
            {
                choices = SlotDisplayNames.ToList(),
                value = SlotDisplayNames[0]
            };
            _slotDropdown.RegisterValueChangedCallback(evt =>
            {
                SlotIndex = Array.IndexOf(SlotDisplayNames, evt.newValue);
                UpdateApiLabel();
                MarkGraphDirty();
            });
            mainContainer.Add(_slotDropdown);

            var descContainer = new VisualElement
            {
                style = { marginTop = 8, marginBottom = 8, paddingLeft = 8, paddingRight = 8, unityTextAlign = TextAnchor.MiddleCenter }
            };

            var descLabel = new Label("Removes character sprite from the novel scene")
            {
                style = { color = new StyleColor(new Color(0.7f, 0.7f, 0.7f, 1f)), fontSize = 10, whiteSpace = WhiteSpace.Normal }
            };

            _apiLabel = new Label()
            {
                style = { color = new StyleColor(new Color(0.5f, 0.7f, 0.9f, 1f)), fontSize = 9, unityFontStyleAndWeight = FontStyle.Italic, marginTop = 4, whiteSpace = WhiteSpace.Normal }
            };

            descContainer.Add(descLabel);
            descContainer.Add(_apiLabel);
            mainContainer.Add(descContainer);

            UpdateSlotVisibility();
            UpdateApiLabel();
        }

        private void UpdateSlotVisibility()
        {
            if (_slotDropdown != null)
                _slotDropdown.style.display = (RemoveMode == RemoveSpriteMode.SpecificSlot) ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void UpdateApiLabel()
        {
            if (_apiLabel == null) return;
            _apiLabel.text = RemoveMode switch
            {
                RemoveSpriteMode.SpecificSlot => $"API: NovellUiController.ClearCharacterSlot({SlotIndex})",
                RemoveSpriteMode.SoloSlot => "API: NovellUiController.ClearSoloSlot()",
                RemoveSpriteMode.AllSlots => "API: NovellUiController.ClearAllCharacters()",
                _ => "API: N/A"
            };
        }

        [Serializable]
        private class SerializedData
        {
            public RemoveSpriteMode RemoveMode;
            public int SlotIndex;
        }

        public override string SerializeNodeData() => JsonUtility.ToJson(new SerializedData { RemoveMode = RemoveMode, SlotIndex = SlotIndex });

        public override void DeserializeNodeData(string jsonData)
        {
            if (string.IsNullOrEmpty(jsonData)) return;
            var d = JsonUtility.FromJson<SerializedData>(jsonData);
            RemoveMode = d.RemoveMode;
            SlotIndex = Mathf.Clamp(d.SlotIndex, 0, 3);

            if (_modeDropdown != null) _modeDropdown.SetValueWithoutNotify(RemoveMode);
            if (_slotDropdown != null) _slotDropdown.SetValueWithoutNotify(SlotDisplayNames[SlotIndex]);
            UpdateSlotVisibility();
            UpdateApiLabel();
        }

        public void UpdateUIFromData()
        {
            if (_modeDropdown != null) _modeDropdown.SetValueWithoutNotify(RemoveMode);
            if (_slotDropdown != null) _slotDropdown.SetValueWithoutNotify(SlotDisplayNames[SlotIndex]);
            UpdateSlotVisibility();
            UpdateApiLabel();
        }

        private void MarkGraphDirty() => GetFirstAncestorOfType<DialogueGraphView>()?.MarkUnsavedChangeWithoutFile();
    }
}
#endif