#if UNITY_EDITOR

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    public class PhoneControlNode : BaseNode
    {
        public PhoneAction Action = PhoneAction.Open;
        private DropdownField _actionDropdown;
        private Label _apiLabel;

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Phone Control";

            var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Single, typeof(float));
            inputPort.portName = "Input";
            inputContainer.Add(inputPort);

            var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
            outputPort.portName = "Next";
            outputContainer.Add(outputPort);

            var choices = new List<string> { "📱 Open Phone", "📴 Close Phone" };
            _actionDropdown = new DropdownField("Action", choices, GetDisplayValue(Action));
            _actionDropdown.RegisterValueChangedCallback(evt =>
            {
                Action = ParseDisplayValue(evt.newValue);
                UpdateApiLabel();
                GetFirstAncestorOfType<DialogueGraphView>()?.MarkUnsavedChangeWithoutFile();
            });
            mainContainer.Add(_actionDropdown);

            var descContainer = new VisualElement
            {
                style =
                {
                    marginTop = 8,
                    marginBottom = 8,
                    paddingLeft = 8,
                    paddingRight = 8,
                    unityTextAlign = TextAnchor.MiddleCenter
                }
            };

            var descLabel = new Label("Controls the Phone overlay (Messenger)")
            {
                style =
                {
                    color = new StyleColor(new Color(0.7f, 0.7f, 0.7f, 1f)),
                    fontSize = 10,
                    whiteSpace = WhiteSpace.Normal
                }
            };

            _apiLabel = new Label()
            {
                style =
                {
                    color = new StyleColor(new Color(0.5f, 0.7f, 0.9f, 1f)),
                    fontSize = 9,
                    unityFontStyleAndWeight = FontStyle.Italic,
                    marginTop = 4,
                    whiteSpace = WhiteSpace.Normal
                }
            };

            descContainer.Add(descLabel);
            descContainer.Add(_apiLabel);
            mainContainer.Add(descContainer);

            UpdateApiLabel();
            SetPosition(new Rect(position, new Vector2(260, 160)));
            RefreshExpandedState();
            RefreshPorts();
            capabilities |= Capabilities.Deletable;
        }

        private void UpdateApiLabel()
        {
            if (_apiLabel == null) return;
            _apiLabel.text = Action == PhoneAction.Open
                ? "API: PhoneController.OpenPhone()"
                : "API: PhoneController.ClosePhone()";
        }

        private static string GetDisplayValue(PhoneAction action) =>
            action == PhoneAction.Open ? "📱 Open Phone" : "📴 Close Phone";

        private static PhoneAction ParseDisplayValue(string display) =>
            display == "📱 Open Phone" ? PhoneAction.Open : PhoneAction.Close;

        public void UpdateUIFromData()
        {
            if (_actionDropdown != null)
                _actionDropdown.SetValueWithoutNotify(GetDisplayValue(Action));

            UpdateApiLabel();
        }

        [Serializable]
        private class SerializedData { public PhoneAction Action; }

        public override string SerializeNodeData() =>
            JsonUtility.ToJson(new SerializedData { Action = Action });

        public override void DeserializeNodeData(string jsonData)
        {
            if (string.IsNullOrEmpty(jsonData)) return;

            var data = JsonUtility.FromJson<SerializedData>(jsonData);
            Action = data.Action;
            UpdateUIFromData();
        }
    }
}
#endif