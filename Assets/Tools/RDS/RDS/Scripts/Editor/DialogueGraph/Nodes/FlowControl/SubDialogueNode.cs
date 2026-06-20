#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    public class SubDialogueNode : BaseNode
    {
        public DialogueContainer SubDialogueContainer;
        public ObjectField containerField;
        private List<Port> outputPorts = new List<Port>();
        private Label _warningLabel;
        private Button _checkPortsButton;

        public void SyncFromUI() => SubDialogueContainer = containerField?.value as DialogueContainer ?? SubDialogueContainer;

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Sub Dialogue";

            // Input port
            var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(float));
            inputPort.portName = "Input";
            inputContainer.Add(inputPort);

            // Container field
            containerField = new ObjectField("Dialogue Container")
            {
                objectType = typeof(DialogueContainer)
            };
            containerField.RegisterValueChangedCallback(evt =>
            {
                SubDialogueContainer = evt.newValue as DialogueContainer;
                UpdateOutputPorts();
            });
            mainContainer.Add(containerField);

            _checkPortsButton = new Button(UpdateOutputPorts)
            {
                text = "🔄 Проверить порты",
                tooltip = "Обновить выходные порты на основе EndNode в поддиалоге"
            };
            _checkPortsButton.style.marginTop = 5;
            _checkPortsButton.style.marginBottom = 5;
            mainContainer.Add(_checkPortsButton);

            _warningLabel = new Label("⚠️ ВАЖНО: Проверяйте порты после изменения поддиалога!")
            {
                style =
                {
                    fontSize = 9,
                    color = Color.red,
                    marginTop = 5,
                    marginBottom = 5,
                    unityFontStyleAndWeight = FontStyle.Bold
                }
            };
            mainContainer.Add(_warningLabel);

            // Info label
            var infoLabel = new Label("Порты создаются автоматически\nна основе EndNode в поддиалоге")
            {
                style =
                {
                    fontSize = 9,
                    color = Color.gray,
                    marginTop = 5
                }
            };
            mainContainer.Add(infoLabel);

            RefreshExpandedState();
            RefreshPorts();
            styleSheets.Add(RdsEditorAssetLoader.LoadStyleSheet("DefNode"));
        }

        public void UpdateOutputPorts()
        {
            var targetGraphView = GetFirstAncestorOfType<DialogueGraphView>();

            var existingOutputPorts = outputContainer.Children().OfType<Port>().ToList();
            foreach (var port in existingOutputPorts)
            {
                var edgesToRemove = port.connections.ToList();
                foreach (var edge in edgesToRemove)
                {
                    edge.input?.Disconnect(edge);
                    edge.output?.Disconnect(edge);
                    if (edge.parent != null && targetGraphView != null)
                    {
                        targetGraphView.RemoveElement(edge);
                    }
                }


                if (port.parent != null)
                    outputContainer.Remove(port);
            }

            outputPorts.Clear();

            if (SubDialogueContainer == null)
            {
                _warningLabel.text = "⚠️ ВАЖНО: Проверяйте порты после изменения поддиалога!";
                _warningLabel.style.color = Color.red;
                RefreshPorts();
                return;
            }

            foreach (var endNodeData in SubDialogueContainer.EndNodeDatas)
            {
                var portName = !string.IsNullOrEmpty(endNodeData.DialogueEndName)
                    ? endNodeData.DialogueEndName
                    : endNodeData.Guid.Substring(0, 8);

                var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                outputPort.portName = portName;
                outputContainer.Add(outputPort);
                outputPorts.Add(outputPort);
            }

            RefreshPorts();
            RefreshExpandedState();

            // Обновляем статус сохранения
            targetGraphView?.MarkUnsavedChangeWithoutFile();

            // 3. ОБНОВЛЕНИЕ ПРЕДУПРЕЖДЕНИЯ
            if (outputPorts.Count > 0)
            {
                _warningLabel.text = $"✅ Найдено портов: {outputPorts.Count}";
                _warningLabel.style.color = Color.green;
            }
            else
            {
                _warningLabel.text = "⚠️ ВАЖНО: Проверяйте порты после изменения поддиалога!";
                _warningLabel.style.color = Color.red;
            }
        }

        [Serializable]
        private class SubDialogueNodeSerializedData
        {
            public string SubDialogueGuid;
            public string SubDialoguePath;
        }

        public override string SerializeNodeData()
        {
            string guid = string.Empty;
            string path = string.Empty;
            if (SubDialogueContainer != null)
            {
                guid = AssetDatabaseHelper.GetAssetGuid(SubDialogueContainer);
                path = GetResourcePath(SubDialogueContainer);
                Debug.Log($"[SubDialogueNode] Serializing: GUID={guid}, Path={path}");
            }
            var data = new SubDialogueNodeSerializedData
            {
                SubDialogueGuid = guid,
                SubDialoguePath = path
            };
            return JsonUtility.ToJson(data);
        }

        public override void DeserializeNodeData(string jsonData)
        {
            var data = JsonUtility.FromJson<SubDialogueNodeSerializedData>(jsonData);

            if (!string.IsNullOrEmpty(data.SubDialogueGuid))
                SubDialogueContainer = AssetDatabaseHelper.LoadAssetFromGuid<DialogueContainer>(data.SubDialogueGuid);
            if (SubDialogueContainer == null && !string.IsNullOrEmpty(data.SubDialoguePath))
                SubDialogueContainer = RdsEditorAssetLoader.LoadDialogue(data.SubDialoguePath);
            if (containerField != null)
                containerField.SetValueWithoutNotify(SubDialogueContainer);

            UpdateOutputPorts();
        }

        private string GetResourcePath(DialogueContainer container)
        {
            if (container == null) return "";
            string path = AssetDatabase.GetAssetPath(container);
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/Resources/"))
                return "";
            path = path.Substring("Assets/Resources/".Length);
            int dotIndex = path.LastIndexOf('.');
            if (dotIndex > 0)
                path = path.Substring(0, dotIndex);
            return path;
        }
    }
}
#endif
