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

            // Info label
            var infoLabel = new Label("Порты создаются автоматически\nна основе EndNode в контейнере")
            {
                style = {
                    fontSize = 9,
                    color = Color.gray,
                    marginTop = 5
                }
            };
            mainContainer.Add(infoLabel);

            RefreshExpandedState();
            RefreshPorts();
            styleSheets.Add(Resources.Load<StyleSheet>("DefNode"));
        }

        // === ИСПРАВЛЕНИЕ: Метод public для доступа из GraphSaveUtility ===
        public void UpdateOutputPorts()
        {
            // === ИСПРАВЛЕНИЕ: Объявляем targetGraphView ОДИН РАЗ в начале метода ===
            var targetGraphView = GetFirstAncestorOfType<DialogueGraphView>();

            // Удаляем старые порты
            foreach (var port in outputPorts.ToList())
            {
                // Отключаем все связи перед удалением
                var edgesToRemove = port.connections.ToList();
                foreach (var edge in edgesToRemove)
                {
                    edge.input?.Disconnect(edge);
                    edge.output?.Disconnect(edge);
                    if (edge.parent != null)
                    {
                        // === ИСПРАВЛЕНИЕ: Используем уже объявленную переменную ===
                        targetGraphView?.RemoveElement(edge);
                    }
                }

                outputContainer.Remove(port);
                outputPorts.Remove(port);
            }

            // Создаем новые порты на основе EndNode в контейнере
            if (SubDialogueContainer == null)
                return;

            foreach (var endNodeData in SubDialogueContainer.EndNodeDatas)
            {
                var portName = !string.IsNullOrEmpty(endNodeData.DialogueEndName)
                    ? endNodeData.DialogueEndName
                    : endNodeData.Guid.Substring(0, 8); // Первые 8 символов GUID

                var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
                outputPort.portName = portName;
                outputContainer.Add(outputPort);
                outputPorts.Add(outputPort);
            }

            RefreshPorts();
            RefreshExpandedState();

            // === ИСПРАВЛЕНИЕ: Используем уже объявленную переменную ===
            targetGraphView?.MarkUnsavedChangeWithoutFile();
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
                // Получаем GUID
                guid = AssetDatabaseHelper.GetAssetGuid(SubDialogueContainer);

                // Получаем путь для Resources
                path = GetResourcePath(SubDialogueContainer);

                // Логирование для отладки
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
            {
                SubDialogueContainer = AssetDatabaseHelper.LoadAssetFromGuid<DialogueContainer>(data.SubDialogueGuid);
            }
            if (SubDialogueContainer == null && !string.IsNullOrEmpty(data.SubDialoguePath))
            {
                SubDialogueContainer = Resources.Load<DialogueContainer>(data.SubDialoguePath);
            }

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