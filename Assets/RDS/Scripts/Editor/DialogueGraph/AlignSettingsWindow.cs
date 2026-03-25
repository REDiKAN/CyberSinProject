// =============================================================================
// AlignSettingsWindow.cs
// Окно настроек для автоматического выравнивания узлов
// =============================================================================
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    public class AlignSettingsWindow : EditorWindow
    {
        private AlignSettings _settings = new AlignSettings();
        private System.Action<AlignSettings> _onApply;

        // UI Elements
        private FloatField _horizontalSpacingField;
        private FloatField _verticalSpacingField;
        private FloatField _layerSpacingField;
        private FloatField _startXField;
        private FloatField _startYField;
        private Toggle _minimizeCrossingsToggle;
        private Toggle _ignoreNoteNodesToggle; // ← ДОБАВЛЕНО: объявление поля

        public static void ShowWindow(System.Action<AlignSettings> onApply, AlignSettings currentSettings = null)
        {
            var window = CreateInstance<AlignSettingsWindow>();
            window._onApply = onApply;

            if (currentSettings != null)
            {
                window._settings = currentSettings;
            }

            window.titleContent = new GUIContent("Align Settings");
            window.minSize = new Vector2(350, 450);
            window.maxSize = new Vector2(350, 450);
            window.ShowUtility();
            window.Initialize();
        }

        private void Initialize()
        {
            var root = rootVisualElement;
            root.style.paddingTop = 10;

            // Заголовок
            var header = new Label("Настройки выравнивания")
            {
                style = {
                    fontSize = 14,
                    unityFontStyleAndWeight = FontStyle.Bold,
                    marginBottom = 15
                }
            };
            root.Add(header);

            // Horizontal Spacing
            var hSpacingLabel = new Label("Horizontal Spacing (между узлами в слое)")
            {
                style = { fontSize = 10, color = Color.gray, marginBottom = 2 }
            };
            root.Add(hSpacingLabel);
            _horizontalSpacingField = new FloatField { value = _settings.HorizontalSpacing };
            root.Add(_horizontalSpacingField);
            root.Add(new Spacer(10));

            // Vertical Spacing
            var vSpacingLabel = new Label("Vertical Spacing (между слоями)")
            {
                style = { fontSize = 10, color = Color.gray, marginBottom = 2 }
            };
            root.Add(vSpacingLabel);
            _verticalSpacingField = new FloatField { value = _settings.VerticalSpacing };
            root.Add(_verticalSpacingField);
            root.Add(new Spacer(10));

            // Layer Spacing
            var lSpacingLabel = new Label("Layer Spacing (отступ между уровнями)")
            {
                style = { fontSize = 10, color = Color.gray, marginBottom = 2 }
            };
            root.Add(lSpacingLabel);
            _layerSpacingField = new FloatField { value = _settings.LayerSpacing };
            root.Add(_layerSpacingField);
            root.Add(new Spacer(10));

            // Start X
            var startXLabel = new Label("Start X (начальная позиция X)")
            {
                style = { fontSize = 10, color = Color.gray, marginBottom = 2 }
            };
            root.Add(startXLabel);
            _startXField = new FloatField { value = _settings.StartX };
            root.Add(_startXField);
            root.Add(new Spacer(10));

            // Start Y
            var startYLabel = new Label("Start Y (начальная позиция Y)")
            {
                style = { fontSize = 10, color = Color.gray, marginBottom = 2 }
            };
            root.Add(startYLabel);
            _startYField = new FloatField { value = _settings.StartY };
            root.Add(_startYField);
            root.Add(new Spacer(10));

            // Minimize Crossings
            _minimizeCrossingsToggle = new Toggle("Minimize Crossings (минимизировать пересечения)")
            {
                value = _settings.MinimizeCrossings,
                style = { marginBottom = 10 }
            };
            root.Add(_minimizeCrossingsToggle);

            // Ignore Note Nodes
            _ignoreNoteNodesToggle = new Toggle("Ignore Note Nodes (не выравнивать заметки)")
            {
                value = _settings.IgnoreNoteNodes,
                tooltip = "Если true, узлы NoteNode останутся на своих местах",
                style = { marginBottom = 20 }
            };
            root.Add(_ignoreNoteNodesToggle);

            root.Add(new Spacer(10));

            // Кнопки
            var buttonRow = new VisualElement
            {
                style = {
                    flexDirection = FlexDirection.Row,
                    justifyContent = Justify.SpaceBetween,
                    marginTop = 10
                }
            };

            var cancelButton = new Button(() => Close()) { text = "Cancel" };
            cancelButton.style.flexGrow = 0.45f;
            buttonRow.Add(cancelButton);

            var applyButton = new Button(ApplySettings) { text = "Apply" };
            applyButton.style.flexGrow = 0.45f;
            buttonRow.Add(applyButton);

            root.Add(buttonRow);

            // Help box
            var helpBox = new HelpBox(
                "EntryNode будет размещён слева, остальные узлы распределены по уровням слева направо.",
                HelpBoxMessageType.Info
            )
            {
                style = {
                    marginTop = 15,
                    fontSize = 9
                }
            };
            root.Add(helpBox);
        }

        private void ApplySettings()
        {
            _settings.HorizontalSpacing = _horizontalSpacingField.value;
            _settings.VerticalSpacing = _verticalSpacingField.value;
            _settings.LayerSpacing = _layerSpacingField.value;
            _settings.StartX = _startXField.value;
            _settings.StartY = _startYField.value;
            _settings.MinimizeCrossings = _minimizeCrossingsToggle.value;
            _settings.IgnoreNoteNodes = _ignoreNoteNodesToggle.value;

            Debug.Log($"[AlignSettings] IgnoreNoteNodes = {_settings.IgnoreNoteNodes}");

            _onApply?.Invoke(_settings);
            Close();
        }

        private class Spacer : VisualElement
        {
            public Spacer(float height)
            {
                style.height = height;
            }
        }
    }
}