using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using UnityEditor.Experimental.GraphView;
using System.Collections.Generic;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// NoteNode - изолированный узел для заметок и аннотаций.
    /// НЕ ИМЕЕТ портов и НЕ УЧАСТВУЕТ в логике соединений графа.
    /// Предназначен исключительно для документирования и комментирования диалогов.
    /// </summary>
    public class NoteNode : BaseNode
    {
        public string NoteText { get; set; } = "";
        public Color BackgroundColor { get; set; } = new Color(1f, 0.98f, 0.77f, 1f);

        // Визуальные связи - ТОЛЬКО для отображения, НЕ создают реальные Edge в графе
        public List<string> ConnectedNodeGuids { get; set; } = new List<string>();

        private Label _previewLabel;
        private Button _editButton;
        private ColorField _colorField;

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Note";

            // === ИЗОЛЯЦИЯ: Полностью очищаем порты ===
            // NoteNode НЕ имеет входных или выходных портов
            // Это делает узел полностью изолированным от логики соединений
            inputContainer.Clear();
            outputContainer.Clear();

            // Оставляем возможность удаления (Ctrl+D или Delete)
            // Оставляем возможность сворачивания для удобства
            capabilities |= Capabilities.Collapsible;

            this.RegisterCallback<AttachToPanelEvent>(OnAttachedToPanel);

            RefreshExpandedState();
            RefreshPorts(); // Важно: обновляем после очистки портов
        }

        private void OnAttachedToPanel(AttachToPanelEvent evt)
        {
            // Создаем превью текста
            _previewLabel = new Label(NoteText)
            {
                style =
                {
                    whiteSpace = WhiteSpace.Normal,
                    overflow = Overflow.Visible,
                    flexGrow = 1,
                    flexShrink = 0,
                    alignSelf = Align.Stretch,
                    fontSize = 11,
                    unityTextAlign = TextAnchor.UpperLeft,
                    marginTop = 5,
                    marginBottom = 5,
                    color = new Color(0.17f, 0.24f, 0.31f), // Темно-синий для лучшей читаемости
                    unityFontStyleAndWeight = FontStyle.Normal
                }
            };
            _previewLabel.AddToClassList("note-preview");
            mainContainer.Add(_previewLabel);

            // Кнопка редактирования
            _editButton = new Button(OpenTextEditor) { text = "✎" };
            _editButton.style.position = Position.Absolute;
            _editButton.style.top = 2;
            _editButton.style.right = 2;
            _editButton.style.width = 24;
            _editButton.style.height = 20;
            _editButton.style.fontSize = 10;
            titleContainer.Add(_editButton);

            // Поле выбора цвета
            _colorField = new ColorField("Background Color");
            _colorField.value = BackgroundColor;
            _colorField.showAlpha = true;
            _colorField.RegisterValueChangedCallback(evt =>
            {
                BackgroundColor = evt.newValue;
                UpdateBackgroundColor();
            });
            mainContainer.Add(_colorField);

            // Загружаем стили
            var styleSheet = RdsEditorAssetLoader.LoadStyleSheet("NoteNode");
            if (styleSheet != null)
                styleSheets.Add(styleSheet);

            UpdateBackgroundColor();

            // Подписываемся на изменение размера текста
            _previewLabel.RegisterCallback<GeometryChangedEvent>(OnPreviewLabelResized);
        }

        private void OnPreviewLabelResized(GeometryChangedEvent evt)
        {
            // Автоматически подстраиваем высоту узла под содержимое
            var contentHeight = _previewLabel.layout.height;
            var minHeight = 120f;
            var newHeight = Mathf.Max(minHeight, contentHeight + 100f); // + отступы для цветового поля и заголовка

            var rect = GetPosition();
            rect.height = newHeight;
            rect.width = Mathf.Max(250f, rect.width); // Минимальная ширина
            SetPosition(rect);
        }

        private void OpenTextEditor()
        {
            var graphView = GetFirstAncestorOfType<DialogueGraphView>();
            if (graphView == null) return;

            graphView.OpenTextEditor(NoteText, GUID, newText =>
            {
                NoteText = newText;
                _previewLabel.text = NoteText;
            });
        }

        private void UpdateBackgroundColor()
        {
            // Применяем цвет фона ко всему узлу
            style.backgroundColor = new StyleColor(BackgroundColor);

            // Автоматически настраиваем цвет текста для контрастности
            UpdateTextContrast();
        }

        private void UpdateTextContrast()
        {
            if (_previewLabel == null) return;

            // Вычисляем яркость фона для определения контрастного цвета текста
            float brightness = BackgroundColor.r * 0.299f + BackgroundColor.g * 0.587f + BackgroundColor.b * 0.114f;

            // Если фон светлый - темный текст, если темный - светлый текст
            if (brightness > 0.6f)
            {
                _previewLabel.style.color = new Color(0.17f, 0.24f, 0.31f); // Темно-синий
            }
            else
            {
                _previewLabel.style.color = new Color(0.95f, 0.95f, 0.95f); // Светлый
            }
        }

        public void SetNoteText(string text)
        {
            NoteText = text ?? "";
            if (_previewLabel != null)
                _previewLabel.text = NoteText;
        }

        public void SetBackgroundColor(Color color)
        {
            BackgroundColor = color;
            if (_colorField != null)
                _colorField.value = color;
            UpdateBackgroundColor();
        }

        // === Визуальные связи (НЕ создают Edge в графе) ===
        // Эти методы могут использоваться для визуального отображения
        // связи заметки с определёнными узлами, но не создают реальных соединений

        public void AddVisualConnection(string targetNodeGuid)
        {
            if (!ConnectedNodeGuids.Contains(targetNodeGuid))
                ConnectedNodeGuids.Add(targetNodeGuid);
        }

        public void RemoveVisualConnection(string targetNodeGuid)
        {
            ConnectedNodeGuids.Remove(targetNodeGuid);
        }

        public void ClearVisualConnections()
        {
            ConnectedNodeGuids.Clear();
        }

        [System.Serializable]
        private class NoteNodeSerializedData
        {
            public string NoteText;
            public Color BackgroundColor;
        }

        public override string SerializeNodeData()
        {
            var data = new NoteNodeSerializedData
            {
                NoteText = NoteText,
                BackgroundColor = BackgroundColor
            };
            return JsonUtility.ToJson(data);
        }

        public override void DeserializeNodeData(string jsonData)
        {
            var data = JsonUtility.FromJson<NoteNodeSerializedData>(jsonData);
            NoteText = data.NoteText;
            BackgroundColor = data.BackgroundColor;

            // Обновление UI
            if (_previewLabel != null)
            {
                _previewLabel.text = NoteText;
            }
            if (_colorField != null)
            {
                _colorField.SetValueWithoutNotify(BackgroundColor);
            }
            UpdateBackgroundColor();
        }
    }
}
