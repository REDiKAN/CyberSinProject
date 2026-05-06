#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    public class SetBgOverlayNode : BaseNode
    {
        // Теперь храним адрес, а не ссылку на объект
        public string SpriteAddress { get; set; }

        private TextField _addressField;

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Set BG Overlay";

            // Input/Output порты
            var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(float));
            inputPort.portName = "Input";
            inputContainer.Add(inputPort);

            var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(float));
            outputPort.portName = "Next";
            outputContainer.Add(outputPort);

            // Поле ввода адреса (поддерживает Ctrl+V)
            _addressField = new TextField("Overlay Address")
            {
                value = SpriteAddress,
                tooltip = "Вставьте Addressable Address сюда (например: Content/Characters/Alise/Overlays/Shower1)"
            };

            _addressField.RegisterValueChangedCallback(evt =>
            {
                SpriteAddress = evt.newValue;
                // Помечаем граф как измененный
                GetFirstAncestorOfType<DialogueGraphView>()?.MarkUnsavedChangeWithoutFile();
            });

            mainContainer.Add(_addressField);

            RefreshExpandedState();
            RefreshPorts();
            capabilities |= Capabilities.Deletable;
            SetPosition(new Rect(position, new Vector2(280f, 120f)));
        }

        [System.Serializable]
        private class SerializedData
        {
            public string SpriteAddress;
        }

        public override string SerializeNodeData()
        {
            return JsonUtility.ToJson(new SerializedData { SpriteAddress = SpriteAddress ?? string.Empty });
        }

        public override void DeserializeNodeData(string jsonData)
        {
            var data = JsonUtility.FromJson<SerializedData>(jsonData);
            SpriteAddress = data.SpriteAddress;

            // Обновляем UI после загрузки данных
            if (_addressField != null)
                _addressField.SetValueWithoutNotify(SpriteAddress);
        }

        public void UpdateUIFromData()
        {
            if (_addressField != null)
                _addressField.SetValueWithoutNotify(SpriteAddress);
        }
    }
}
#endif