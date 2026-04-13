#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    public class SwitchUIModeNode : BaseNode
    {
        public enum UIMode { Messenger = 0, VisualNovel = 1 }
        public UIMode TargetUIMode = UIMode.Messenger;
        public DropdownField uiModeDropdown;

        private static readonly List<string> UIModeOptions = new List<string> { "📱 Messenger", "📖 VisualNovel" };
        private const float TRANSITION_DELAY = 3f;

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Switch UI Mode";

            var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Single, typeof(float));
            inputPort.portName = "Input"; inputContainer.Add(inputPort);

            var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
            outputPort.portName = "Output"; outputContainer.Add(outputPort);

            uiModeDropdown = new DropdownField("Display Mode", UIModeOptions, 0);
            uiModeDropdown.RegisterValueChangedCallback(evt =>
            {
                int idx = UIModeOptions.IndexOf(evt.newValue);
                if (idx >= 0) TargetUIMode = (UIMode)idx;
            });
            mainContainer.Add(uiModeDropdown);
            mainContainer.Add(new Label("Переключает режим отображения диалога") { style = { fontSize = 9, color = Color.gray, marginTop = 5 } });
            mainContainer.Add(new Label($"⏱ Задержка перехода: {TRANSITION_DELAY:F1} сек (фикс.)") { style = { fontSize = 9, color = new Color(0.7f, 0.85f, 1f), unityFontStyleAndWeight = FontStyle.Italic, marginTop = 5 } });

            RefreshExpandedState();
            RefreshPorts();
        }

        [System.Serializable] private class SerializedData { public int TargetUIModeIndex; }
        public override string SerializeNodeData() => JsonUtility.ToJson(new SerializedData { TargetUIModeIndex = (int)TargetUIMode });
        public override void DeserializeNodeData(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            var data = JsonUtility.FromJson<SerializedData>(json);
            TargetUIMode = (UIMode)Mathf.Clamp(data.TargetUIModeIndex, 0, 1);
            if (uiModeDropdown != null) uiModeDropdown.SetValueWithoutNotify(UIModeOptions[(int)TargetUIMode]);
        }
        public int GetTargetUIModeIndex() => (int)TargetUIMode;
    }
}
#endif