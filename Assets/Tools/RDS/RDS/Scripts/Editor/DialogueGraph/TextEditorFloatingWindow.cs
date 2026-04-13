using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using DialogueSystem.Editor;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// Независимое окно редактора текста.
    /// ИСПРАВЛЕНИЕ: Использует FindObjectsOfTypeAll для поиска окна, 
    /// что предотвращает создание дубликатов после перекомпиляции скриптов.
    /// </summary>
    public class TextEditorFloatingWindow : EditorWindow
    {
        private static TextEditorFloatingWindow _instance;
        private TextEditorModalWindow _textEditorUI;
        private DialogueGraphView _graphView;
        private string _nodeGuid;
        private Action<string> _onTextChanged;

        private const string PREF_KEY_RECT = "RDS_DialogueSystem.TextEditorWindow_Rect";

        /// <summary>
        /// Открывает или обновляет существующее окно редактора.
        /// </summary>
        public static TextEditorFloatingWindow Show(DialogueGraphView graphView, string initialText, string nodeGuid, Action<string> onTextChanged)
        {
            // 1. Проверяем статическую ссылку
            if (_instance != null)
            {
                _instance.UpdateContent(graphView, initialText, nodeGuid, onTextChanged);
                _instance.Focus();
                return _instance;
            }

            // 2. ЗАЩИТА ОТ ДУБЛИКАТОВ: Ищем окно в памяти, если ссылка была утеряна (например, после компиляции)
            var existingWindows = Resources.FindObjectsOfTypeAll<TextEditorFloatingWindow>();
            foreach (var window in existingWindows)
            {
                if (window != null)
                {
                    // Нашли "потерянное" окно, присваиваем ссылку и обновляем
                    _instance = window;
                    _instance.UpdateContent(graphView, initialText, nodeGuid, onTextChanged);
                    _instance.Focus();
                    return _instance;
                }
            }

            // 3. Если окна нет, создаём новое
            var newWindow = CreateInstance<TextEditorFloatingWindow>();
            newWindow.titleContent = new GUIContent("Text Editor");
            newWindow._graphView = graphView;
            newWindow._nodeGuid = nodeGuid;
            newWindow._onTextChanged = onTextChanged;

            newWindow.LoadPersistedRect();
            newWindow.InitializeUI(initialText);
            newWindow.Show();

            _instance = newWindow;
            return newWindow;
        }

        /// <summary>
        /// Обновляет данные окна без его пересоздания.
        /// </summary>
        private void UpdateContent(DialogueGraphView graphView, string initialText, string nodeGuid, Action<string> onTextChanged)
        {
            _graphView = graphView;
            _nodeGuid = nodeGuid;
            _onTextChanged = onTextChanged;

            if (_textEditorUI != null)
            {
                _textEditorUI.UpdateText(initialText);
                _textEditorUI.SetNodeGuid(nodeGuid);
            }

            // Визуально показываем, какой узел сейчас редактируется
            string shortGuid = nodeGuid.Length > 8 ? nodeGuid.Substring(0, 8) + "..." : nodeGuid;
            titleContent = new GUIContent($"Text Editor [{shortGuid}]");
        }

        private void InitializeUI(string initialText)
        {
            _textEditorUI = new TextEditorModalWindow(_graphView, initialText, _nodeGuid, _onTextChanged);

            // Отключаем масштабирование, растягиваем на 100%
            _textEditorUI.style.minWidth = 0;
            _textEditorUI.style.maxWidth = float.MaxValue;
            _textEditorUI.style.minHeight = 0;
            _textEditorUI.style.maxHeight = float.MaxValue;
            _textEditorUI.style.width = Length.Percent(100);
            _textEditorUI.style.height = Length.Percent(100);
            _textEditorUI.style.flexGrow = 1;
            _textEditorUI.style.scale = new StyleScale(new Vector3(1f, 1f, 1f));

            minSize = new Vector2(500, 350);
            maxSize = new Vector2(3840, 2160);

            rootVisualElement.style.flexDirection = FlexDirection.Column;
            rootVisualElement.Add(_textEditorUI);

            rootVisualElement.RegisterCallback<KeyDownEvent>(OnGlobalKeyDown);
        }

        private void OnGlobalKeyDown(KeyDownEvent evt)
        {
            if (!evt.ctrlKey) return;

            if (evt.keyCode == KeyCode.Z && _graphView.undoManager.CanUndo())
            {
                _graphView.undoManager.Undo();
                evt.StopPropagation();
            }
            else if (evt.keyCode == KeyCode.Y && _graphView.undoManager.CanUndo())
            {
                _graphView.undoManager.Undo();
                evt.StopPropagation();
            }
        }

        private void LoadPersistedRect()
        {
            string saved = EditorPrefs.GetString(PREF_KEY_RECT, "");
            if (!string.IsNullOrEmpty(saved))
            {
                var rect = JsonUtility.FromJson<SerializableRect>(saved);
                this.position = new Rect(rect.x, rect.y, Mathf.Max(500, rect.width), Mathf.Max(350, rect.height));
            }
            else
            {
                this.position = new Rect(100, 100, 650, 500);
            }
        }

        private void OnDestroy()
        {
            var rect = new SerializableRect
            {
                x = this.position.x,
                y = this.position.y,
                width = this.position.width,
                height = this.position.height
            };
            EditorPrefs.SetString(PREF_KEY_RECT, JsonUtility.ToJson(rect));

            if (_textEditorUI != null)
            {
                _textEditorUI.RemoveFromHierarchy();
                _textEditorUI = null;
            }
            rootVisualElement.UnregisterCallback<KeyDownEvent>(OnGlobalKeyDown);

            // Сбрасываем ссылку только если уничтожаемое окно — это наш экземпляр
            if (_instance == this) _instance = null;

            _graphView?.Focus();
        }

        [Serializable]
        private class SerializableRect
        {
            public float x, y, width, height;
        }
    }
}