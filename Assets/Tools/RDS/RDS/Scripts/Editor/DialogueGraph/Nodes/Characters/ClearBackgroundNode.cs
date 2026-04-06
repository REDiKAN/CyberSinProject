// File: Assets/RDS/Scripts/Editor/DialogueGraph/Nodes/Characters/ClearBackgroundNode.cs
// Нода для очистки фонового изображения в новелле
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// Нода для очистки фонового изображения в Novel-режиме.
    /// Вызывает NovellUiController.Instance.ClearBackground() при выполнении.
    /// </summary>
    public class ClearBackgroundNode : BaseNode
    {
        #region Инициализация

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Clear Background";

            // === Порты ===
            var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(float));
            inputPort.portName = "Input";
            inputContainer.Add(inputPort);

            var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Multi, typeof(float));
            outputPort.portName = "Next";
            outputContainer.Add(outputPort);

            // === Описание внутри ноды ===
            var descriptionContainer = new VisualElement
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

            var descriptionLabel = new Label("Clears the novel background image")
            {
                style =
                {
                    color = new StyleColor(new Color(0.7f, 0.7f, 0.7f, 1f)),
                    fontSize = 10,
                    whiteSpace = WhiteSpace.Normal
                }
            };

            var apiLabel = new Label("API: NovellUiController.ClearBackground()")
            {
                style =
                {
                    color = new StyleColor(new Color(0.5f, 0.7f, 0.9f, 1f)),
                    fontSize = 9,
                    unityFontStyleAndWeight = FontStyle.Italic,
                    marginTop = 4
                }
            };

            descriptionContainer.Add(descriptionLabel);
            descriptionContainer.Add(apiLabel);
            mainContainer.Add(descriptionContainer);

            // === Финализация ===
            RefreshExpandedState();
            RefreshPorts();
            capabilities |= Capabilities.Deletable;

            // Установка размера ноды (компактная, без превью)
            SetPosition(new Rect(position, new Vector2(220, 140)));
        }

        #endregion

        #region Сериализация

        [System.Serializable]
        private class ClearBackgroundNodeSerializedData
        {
            // Без дополнительных полей — нода не содержит данных
        }

        public override string SerializeNodeData()
        {
            // Возвращаем пустой JSON для совместимости
            return "{}";
        }

        public override void DeserializeNodeData(string jsonData)
        {
            // Нет данных для десериализации
        }

        #endregion
    }
}
