using DialogueSystem.Editor.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Модальное окно для редактирования текста в узлах диалогового графа.
/// Поддерживает форматирование TMP, undo/redo, панель эмодзи и сохранение UI-состояния.
/// </summary>
public class TextEditorModalWindow : VisualElement
{
    private const string PREF_KEY_WIDTH = "RDS_DialogueSystem.TextEdit_Width";
    private const string PREF_KEY_HEIGHT = "RDS_DialogueSystem.TextEdit_Height";
    private const float MIN_WIDTH = 400f;
    private const float MIN_HEIGHT = 300f;
    private const float MAX_WIDTH = 1050f;
    private const float MAX_HEIGHT = 900f;
    private const float DEFAULT_WIDTH = 600f;
    private const float DEFAULT_HEIGHT = 450f;

    private IMGUIContainer _imguiContainer;
    private string _text;
    private int _selectionStart;
    private int _selectionEnd;
    private Label _guidLabel;
    private string _nodeGuid;
    private Action<string> _onTextChanged;
    private DialogueGraphView _graphView;
    private bool _hotkeysEnabled;
    private FixedTextEditorResizeHandle _resizeHandle;
    private int _cachedEditorFontSize = 14;
    private Button _emojiToggleButton;
    private EmojiPickerPanel _emojiPickerPanel;
    private bool _isEmojiPanelVisible = false;
    private TextEditor _cachedTextEditor;
    private readonly int _maxHistorySteps = 50;
    private readonly List<string> _undoStack = new List<string>();
    private readonly List<string> _redoStack = new List<string>();
    private bool _isUndoRedoOperation = false;

    /// <summary>
    /// Инициализирует окно редактора текста.
    /// </summary>
    public TextEditorModalWindow(DialogueGraphView graphView, string initialText, string nodeGuid, Action<string> onTextChanged)
    {
        _graphView = graphView;
        _text = initialText ?? "";
        _nodeGuid = nodeGuid;
        _onTextChanged = onTextChanged;

        var settings = LoadDialogueSettings();
        _hotkeysEnabled = settings == null || settings.General.EnableHotkeyUndoRedo;
        _cachedEditorFontSize = settings?.UI.EditorTextFontSize ?? 14;

        style.flexDirection = FlexDirection.Column;
        style.backgroundColor = new StyleColor(new Color(0.15f, 0.15f, 0.15f));
        style.borderTopWidth = 1; style.borderBottomWidth = 1; style.borderLeftWidth = 1; style.borderRightWidth = 1;
        style.borderTopColor = style.borderBottomColor = style.borderLeftColor = style.borderRightColor = new StyleColor(new Color(0.3f, 0.3f, 0.3f));
        style.paddingTop = 8; style.paddingBottom = 8; style.paddingLeft = 8; style.paddingRight = 8;

        style.minWidth = MIN_WIDTH; style.maxWidth = MAX_WIDTH;
        style.minHeight = MIN_HEIGHT; style.maxHeight = MAX_HEIGHT;

        // Загрузка сохраненных размеров из EditorPrefs
        LoadSavedDimensions();

        // === HEADER ===
        var header = new VisualElement
        {
            style = { flexDirection = FlexDirection.Row, justifyContent = Justify.SpaceBetween, alignItems = Align.Center, marginBottom = 5 }
        };
        var title = new Label("Edit Text") { style = { fontSize = 12, unityFontStyleAndWeight = FontStyle.Bold } };
        var closeButton = new Button(() => Close()) { text = "×", style = { width = 24, height = 20, marginLeft = 10 } };
        header.Add(title); header.Add(closeButton);
        Add(header);

        // === FORMATTING TOOLS ===
        var formatHeader = new Label("Formatting Tools") { style = { fontSize = 10, color = Color.gray, alignSelf = Align.FlexStart, marginBottom = 4 } };
        Add(formatHeader);

        var formattingGroup = new VisualElement
        {
            style = { paddingTop = 8, paddingBottom = 8, paddingLeft = 8, paddingRight = 8, marginBottom = 8, flexWrap = Wrap.Wrap,
                flexDirection = FlexDirection.Row, alignItems = Align.FlexStart, justifyContent = Justify.FlexStart, minHeight = 36, flexGrow = 0 }
        };

        AddButton(formattingGroup, "B", "<b>", "</b>", "жирный текст");
        AddButton(formattingGroup, "I", "<i>", "</i>", "курсив");
        AddButton(formattingGroup, "S", "<s>", "</s>", "зачёркнутый");
        AddButton(formattingGroup, "U", "<u>", "</u>", "подчёркнутый");

        var btnColor = new Button(OpenColorPicker) { text = "Цвет" };
        var btnSize = new Button(OpenSizePicker) { text = "Размер" };
        var btnSprite = new Button(OpenSpritePicker) { text = "Спрайт" };
        var btnLink = new Button(OpenLinkPicker) { text = "Ссылка" };
        var btnAlign = new Button(OpenAlignPicker) { text = "Выравн." };
        var btnGradient = new Button(() => WrapSelection("<gradient>", "</gradient>", "градиент")) { text = "Град." };
        var btnOutline = new Button(() => WrapSelection("<outline>", "</outline>", "обводка")) { text = "Outline" };
        var btnSoftShadow = new Button(() => WrapSelection("<soft-shadow>", "</soft-shadow>", "тень")) { text = "Shadow" };

        var advancedButtons = new[] { btnColor, btnSize, btnSprite, btnLink, btnAlign, btnGradient, btnOutline, btnSoftShadow };
        foreach (var btn in advancedButtons) { btn.style.marginRight = 4; btn.style.marginBottom = 4; btn.style.height = 24; formattingGroup.Add(btn); }
        Add(formattingGroup);

        // === CONVERT TOOLBAR ===
        var convertToolbar = new VisualElement { style = { flexDirection = FlexDirection.Row, justifyContent = Justify.FlexEnd } };
        var btnToTMP = new Button(ConvertToTMP) { text = "→ TMP", style = { backgroundColor = new StyleColor(new Color(0.2f, 0.4f, 0.6f)), color = Color.white, marginLeft = 4 } };
        var btnToMD = new Button(ConvertToMarkdown) { text = "← MD", style = { backgroundColor = new StyleColor(new Color(0.4f, 0.2f, 0.6f)), color = Color.white, marginLeft = 4 } };
        convertToolbar.Add(btnToTMP); convertToolbar.Add(btnToMD);
        Add(convertToolbar);

        // === IMGUI TEXT AREA ===
        _imguiContainer = new IMGUIContainer(() =>
        {
            GUIStyle editorStyle = new GUIStyle(EditorStyles.textArea) { fontSize = _cachedEditorFontSize, wordWrap = true, richText = false };
            EditorGUI.BeginChangeCheck();
            var rect = GUILayoutUtility.GetRect(0, 1000, 200, 600);
            var newText = GUI.TextArea(rect, _text, editorStyle);

            if (_hotkeysEnabled && Event.current.type == EventType.KeyDown && Event.current.control)
            {
                if (Event.current.keyCode == KeyCode.Z && !_isUndoRedoOperation) { PerformUndo(); Event.current.Use(); GUI.changed = true; return; }
                if (Event.current.keyCode == KeyCode.Y && !_isUndoRedoOperation) { PerformRedo(); Event.current.Use(); GUI.changed = true; return; }
            }

            if (Event.current.type == EventType.Repaint && GUIUtility.keyboardControl > 0)
            {
                var editor = GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl) as TextEditor;
                if (editor != null) { _selectionStart = editor.cursorIndex; _selectionEnd = editor.selectIndex; }
            }

            if (EditorGUI.EndChangeCheck() && !_isUndoRedoOperation)
            {
                PushToUndoStack(_text);
                _text = newText;
                _onTextChanged?.Invoke(_text);
                _redoStack.Clear();
            }
        });
        _imguiContainer.style.flexGrow = 1;
        Add(_imguiContainer);

        // === BOTTOM BUTTONS ===
        var buttonRow = new VisualElement { style = { flexDirection = FlexDirection.Row, justifyContent = Justify.SpaceBetween } };
        var undoBtn = new Button(PerformUndo) { text = "Undo" };
        var redoBtn = new Button(PerformRedo) { text = "Redo" };
        _imguiContainer.RegisterCallback<GeometryChangedEvent>(_ => { undoBtn.SetEnabled(_undoStack.Count > 0); redoBtn.SetEnabled(_redoStack.Count > 0); });
        buttonRow.Add(undoBtn); buttonRow.Add(redoBtn);
        buttonRow.Add(new Button(() => EditorGUIUtility.systemCopyBuffer = _text) { text = "Copy" });
        buttonRow.Add(new Button(() =>
        {
            if (!string.IsNullOrEmpty(EditorGUIUtility.systemCopyBuffer))
            {
                _text = EditorGUIUtility.systemCopyBuffer;
                _onTextChanged?.Invoke(_text);
                PushToUndoStack(_text);
                _redoStack.Clear();
            }
        })
        { text = "Paste" });
        buttonRow.Add(new Button(() => { _text = ""; _onTextChanged?.Invoke(""); PushToUndoStack(""); _redoStack.Clear(); }) { text = "Clear" });
        Add(buttonRow);

        _guidLabel = new Label($"Node GUID: {_nodeGuid}") { style = { fontSize = 9, color = Color.gray, marginTop = 8 } };
        Add(_guidLabel);

        // === RESIZE HANDLE & EMOJI ===
        _resizeHandle = new FixedTextEditorResizeHandle(this);
        Add(_resizeHandle);

        _emojiToggleButton = new Button(ToggleEmojiPanelVisibility) { text = "😀", tooltip = "Toggle Emoji Panel", style = { width = 32, height = 24, fontSize = 14, marginRight = 4, marginBottom = 4 } };
        formattingGroup.Add(_emojiToggleButton);

        _emojiPickerPanel = new EmojiPickerPanel();
        _emojiPickerPanel.OnEmojiSelected += InsertEmojiAtCursor;
        _emojiPickerPanel.style.display = DisplayStyle.None;
        _emojiPickerPanel.style.position = Position.Absolute;
        _emojiPickerPanel.style.bottom = 0;
        _emojiPickerPanel.style.right = 0;
        Add(_emojiPickerPanel);

        // Фоллбэк на случай программного удаления элемента из иерархии
        RegisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);
    }

    #region Персистентность UI

    /// <summary>
    /// Загружает сохраненные размеры окна из EditorPrefs.
    /// </summary>
    private void LoadSavedDimensions()
    {
        float savedWidth = EditorPrefs.GetFloat(PREF_KEY_WIDTH, DEFAULT_WIDTH);
        float savedHeight = EditorPrefs.GetFloat(PREF_KEY_HEIGHT, DEFAULT_HEIGHT);

        style.width = Mathf.Clamp(savedWidth, MIN_WIDTH, MAX_WIDTH);
        style.height = Mathf.Clamp(savedHeight, MIN_HEIGHT, MAX_HEIGHT);
    }

    /// <summary>
    /// Сохраняет текущие размеры окна в EditorPrefs.
    /// </summary>
    private void SaveDimensions()
    {
        float currentWidth = layout.width > 0 ? layout.width : DEFAULT_WIDTH;
        float currentHeight = layout.height > 0 ? layout.height : DEFAULT_HEIGHT;

        EditorPrefs.SetFloat(PREF_KEY_WIDTH, Mathf.Clamp(currentWidth, MIN_WIDTH, MAX_WIDTH));
        EditorPrefs.SetFloat(PREF_KEY_HEIGHT, Mathf.Clamp(currentHeight, MIN_HEIGHT, MAX_HEIGHT));
    }

    private void OnDetachFromPanel(DetachFromPanelEvent evt)
    {
        SaveDimensions();
        UnregisterCallback<DetachFromPanelEvent>(OnDetachFromPanel);
    }

    #endregion

    #region Эмодзи

    private void ToggleEmojiPanelVisibility()
    {
        _isEmojiPanelVisible = !_isEmojiPanelVisible;
        _emojiPickerPanel.style.display = _isEmojiPanelVisible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    private void InsertEmojiAtCursor(string emoji)
    {
        if (string.IsNullOrEmpty(emoji)) return;
        PushToUndoStack(_text);
        _text += emoji;
        _selectionStart = _selectionEnd = _text.Length;
        _onTextChanged?.Invoke(_text);
        _imguiContainer.MarkDirtyRepaint();
        _imguiContainer.Focus();
    }

    #endregion

    #region Утилиты и Настройки

    private DialogueSettingsData LoadDialogueSettings()
    {
        string[] guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
        if (guids.Length == 0) return null;
        return AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(AssetDatabase.GUIDToAssetPath(guids[0]));
    }

    private void AddButton(VisualElement parent, string label, string openTag, string closeTag, string placeholder)
    {
        var btn = new Button(() => WrapSelection(openTag, closeTag, placeholder)) { text = label, style = { marginRight = 4, width = 40, height = 24 } };
        parent.Add(btn);
    }

    private TextEditor GetActiveTextEditor()
    {
        if (GUIUtility.keyboardControl > 0) _cachedTextEditor = GUIUtility.GetStateObject(typeof(TextEditor), GUIUtility.keyboardControl) as TextEditor;
        return _cachedTextEditor;
    }

    #endregion

    #region Обертка выделения и Undo/Redo

    private void WrapSelection(string openTag, string closeTag, string placeholder)
    {
        if (_text == null) return;
        int start = Math.Min(_selectionStart, _selectionEnd);
        int end = Math.Max(_selectionStart, _selectionEnd);
        start = Math.Clamp(start, 0, _text.Length);
        end = Math.Clamp(end, 0, _text.Length);
        string selected = _text.Substring(start, end - start);
        if (string.IsNullOrEmpty(selected)) selected = placeholder;

        PushToUndoStack(_text);
        _text = _text.Substring(0, start) + openTag + selected + closeTag + _text.Substring(end);
        _selectionStart = start + openTag.Length;
        _selectionEnd = _selectionStart + selected.Length;
        _onTextChanged?.Invoke(_text);
        _imguiContainer.MarkDirtyRepaint();
    }

    private string GetSelectedOrPlaceholder(string placeholder)
    {
        int start = Math.Min(_selectionStart, _selectionEnd);
        int end = Math.Max(_selectionStart, _selectionEnd);
        string selected = _text.Substring(start, end - start);
        if (string.IsNullOrEmpty(selected)) { selected = placeholder; _selectionStart = _selectionEnd = start; }
        return selected;
    }

    private void PushToUndoStack(string state)
    {
        _undoStack.Add(state);
        if (_undoStack.Count > _maxHistorySteps) _undoStack.RemoveAt(0);
    }

    private void PerformUndo()
    {
        if (_undoStack.Count == 0) return;
        _isUndoRedoOperation = true;
        _redoStack.Add(_text);
        _text = _undoStack[_undoStack.Count - 1];
        _undoStack.RemoveAt(_undoStack.Count - 1);
        _onTextChanged?.Invoke(_text);
        _isUndoRedoOperation = false;
        _imguiContainer.MarkDirtyRepaint();
        GUI.changed = true;
    }

    private void PerformRedo()
    {
        if (_redoStack.Count == 0) return;
        _isUndoRedoOperation = true;
        _undoStack.Add(_text);
        _text = _redoStack[_redoStack.Count - 1];
        _redoStack.RemoveAt(_redoStack.Count - 1);
        _onTextChanged?.Invoke(_text);
        _isUndoRedoOperation = false;
        _imguiContainer.MarkDirtyRepaint();
        GUI.changed = true;
    }

    #endregion

    #region Модальные окна форматирования

    private VisualElement CreateModalBase()
    {
        var modal = new VisualElement { style = { backgroundColor = new StyleColor(new Color(0.2f, 0.2f, 0.2f)), paddingTop = 10, paddingBottom = 10, paddingLeft = 10, paddingRight = 10, marginTop = 10, marginBottom = 10, borderTopLeftRadius = 4, borderTopRightRadius = 4, borderBottomLeftRadius = 4, borderBottomRightRadius = 4 } };
        return modal;
    }

    private void AddModalButtons(VisualElement modal, Button confirm, Action onCancel)
    {
        var btnRow = new VisualElement { style = { flexDirection = FlexDirection.Row, marginTop = 5 } };
        btnRow.Add(confirm);
        btnRow.Add(new Button(onCancel) { text = "Отмена" });
        modal.Add(btnRow);
    }

    private void OpenColorPicker()
    {
        string selected = GetSelectedOrPlaceholder("цветной текст");
        var modal = CreateModalBase();
        var colorField = new ColorField("Цвет") { value = Color.white };
        var confirm = new Button(() => { WrapSelection($"<color=#{ColorUtility.ToHtmlStringRGB(colorField.value)}>", "</color>", selected); modal.RemoveFromHierarchy(); _imguiContainer.MarkDirtyRepaint(); }) { text = "OK" };
        AddModalButtons(modal, confirm, () => modal.RemoveFromHierarchy());
        modal.Add(new Label("Выберите цвет:")); modal.Add(colorField);
        this.parent?.Add(modal);
    }

    private void OpenSizePicker()
    {
        var modal = CreateModalBase();
        var intField = new IntegerField("Значение (%)") { value = 100 };
        var confirm = new Button(() => { WrapSelection($"<size={intField.value}%>", "</size>", "текст"); modal.RemoveFromHierarchy(); _imguiContainer.MarkDirtyRepaint(); }) { text = "OK" };
        AddModalButtons(modal, confirm, () => modal.RemoveFromHierarchy());
        modal.Add(new Label("Введите размер (%):")); modal.Add(intField);
        this.parent?.Add(modal);
    }

    private void OpenSpritePicker()
    {
        var modal = CreateModalBase();
        var textField = new TextField("Имя спрайта") { value = "my_sprite" };
        var confirm = new Button(() =>
        {
            if (!string.IsNullOrWhiteSpace(textField.value))
            {
                string tag = $"<sprite name=\"{textField.value.Trim()}\">";
                int start = Math.Min(_selectionStart, _selectionEnd);
                int end = Math.Max(_selectionStart, _selectionEnd);
                PushToUndoStack(_text);
                _text = _text.Substring(0, start) + tag + _text.Substring(end);
                _selectionStart = _selectionEnd = start + tag.Length;
                _onTextChanged?.Invoke(_text);
            }
            modal.RemoveFromHierarchy(); _imguiContainer.MarkDirtyRepaint();
        })
        { text = "OK" };
        AddModalButtons(modal, confirm, () => modal.RemoveFromHierarchy());
        modal.Add(new Label("Введите имя спрайта:")); modal.Add(textField);
        this.parent?.Add(modal);
    }

    private void OpenLinkPicker()
    {
        var modal = CreateModalBase();
        var textField = new TextField("URL") { value = "https://example.com" };
        var confirm = new Button(() =>
        {
            if (!string.IsNullOrWhiteSpace(textField.value))
            {
                string url = textField.value.Trim();
                WrapSelection($"<link=\"{url}\"><u>", "</u></link>", "ссылка");
            }
            modal.RemoveFromHierarchy(); _imguiContainer.MarkDirtyRepaint();
        })
        { text = "OK" };
        AddModalButtons(modal, confirm, () => modal.RemoveFromHierarchy());
        modal.Add(new Label("Введите URL ссылки:")); modal.Add(textField);
        this.parent?.Add(modal);
    }

    private void OpenAlignPicker()
    {
        var modal = CreateModalBase();
        var choices = new List<string> { "left", "center", "right", "justified" };
        var dropdown = new DropdownField(choices, 0);
        var confirm = new Button(() => { WrapSelection($"<align={choices[dropdown.index]}>", "</align>", "выровненный текст"); modal.RemoveFromHierarchy(); _imguiContainer.MarkDirtyRepaint(); }) { text = "OK" };
        var cancel = new Button(() => modal.RemoveFromHierarchy()) { text = "Отмена" };
        var btnRow = new VisualElement { style = { flexDirection = FlexDirection.Row, marginTop = 5 } };
        btnRow.Add(confirm); btnRow.Add(cancel);
        modal.Add(new Label("Выберите выравнивание:")); modal.Add(dropdown); modal.Add(btnRow);
        this.parent?.Add(modal);
    }

    #endregion

    #region Публичный API

    public void UpdateText(string newText)
    {
        _text = newText ?? "";
        _imguiContainer?.MarkDirtyRepaint();
    }

    public void SetNodeGuid(string guid)
    {
        _nodeGuid = guid;
        if (_guidLabel != null)
            _guidLabel.text = $"Node GUID: {guid}";
    }

    /// <summary>
    /// Обновляет контент уже открытого окна без пересоздания.
    /// Сохраняет позицию, размеры и настройки лейаута, но сбрасывает Undo/Redo
    /// для предотвращения загрязнения истории при переключении узлов.
    /// </summary>
    public void RefreshContent(string initialText, string nodeGuid, Action<string> onTextChanged)
    {
        _nodeGuid = nodeGuid;
        _onTextChanged = onTextChanged;
        _text = initialText ?? "";
        _undoStack.Clear();
        _redoStack.Clear();

        if (_guidLabel != null)
            _guidLabel.text = $"Node GUID: {nodeGuid}";

        _imguiContainer?.MarkDirtyRepaint();
        this.Focus();
    }


    public void Close()
    {
        // 1. Сохраняем текущий масштаб перед закрытием
        SaveDimensions();

        _graphView?.ClearNodeHighlight();
        _undoStack.Clear();
        _redoStack.Clear();

        if (_resizeHandle != null)
        {
            _resizeHandle.Cleanup();
            _resizeHandle = null;
        }

        this.RemoveFromHierarchy();
        _graphView?.RemoveEditorClickMask();

        if (_graphView != null)
        {
            _graphView._activeTextEditorWindow = null;
            _graphView.Focus();
        }
    }

    private void ConvertToTMP()
    {
        if (string.IsNullOrEmpty(_text)) return;
        _text = MarkdownToTMP.Convert(_text);
        _onTextChanged?.Invoke(_text);
        _imguiContainer.MarkDirtyRepaint();
    }

    private void ConvertToMarkdown()
    {
        if (string.IsNullOrEmpty(_text)) return;
        _text = TMPToMarkdown.Convert(_text);
        _onTextChanged?.Invoke(_text);
        _imguiContainer.MarkDirtyRepaint();
    }

    #endregion

    #region Внутренний класс ResizeHandle

    /// <summary>
    /// Изолированный класс масштабирования с корректной позицией и логикой.
    /// </summary>
    private class FixedTextEditorResizeHandle : VisualElement
    {
        private readonly VisualElement _targetElement;
        private readonly VisualElement _eventTarget;
        private bool _isDragging;
        private Vector2 _startPosition;
        private Vector2 _startSize;
        private const float HANDLE_SIZE = 20f;

        public FixedTextEditorResizeHandle(VisualElement targetElement)
        {
            _targetElement = targetElement;
            _eventTarget = targetElement;
            InitializeHandle();
            RegisterCallbacks();
        }

        private void InitializeHandle()
        {
            style.position = Position.Absolute;
            style.bottom = 0;
            style.left = 0;
            style.width = HANDLE_SIZE;
            style.height = HANDLE_SIZE;
            style.backgroundImage = new StyleBackground(CreateResizeHandleTexture());
            style.opacity = 0.6f;
            RegisterCallback<MouseEnterEvent>(OnMouseEnter);
            RegisterCallback<MouseLeaveEvent>(OnMouseLeave);
        }

        private void OnMouseEnter(MouseEnterEvent evt)
        {
            if (!_isDragging) { style.opacity = 1f; style.scale = new StyleScale(new Vector3(1.1f, 1.1f, 1f)); }
        }
        private void OnMouseLeave(MouseLeaveEvent evt)
        {
            if (!_isDragging) { style.opacity = 0.6f; style.scale = new StyleScale(new Vector3(1f, 1f, 1f)); }
        }

        private Texture2D CreateResizeHandleTexture()
        {
            var texture = new Texture2D(16, 16);
            Color[] pixels = new Color[256];
            for (int i = 0; i < 256; i++)
            {
                int x = i % 16;
                int y = i / 16;
                pixels[i] = ((x + y) % 4 == 0) ? new Color(0.7f, 0.7f, 0.7f, 0.8f) : Color.clear;
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private void RegisterCallbacks()
        {
            RegisterCallback<MouseDownEvent>(OnMouseDown, TrickleDown.TrickleDown);
            _eventTarget.RegisterCallback<MouseMoveEvent>(OnMouseMove, TrickleDown.TrickleDown);
            _eventTarget.RegisterCallback<MouseUpEvent>(OnMouseUp, TrickleDown.TrickleDown);
            _eventTarget.RegisterCallback<MouseLeaveEvent>(OnEventTargetLeave, TrickleDown.TrickleDown);
        }

        private void OnMouseDown(MouseDownEvent evt)
        {
            if (evt.button != 0) return;
            _isDragging = true;
            _startPosition = evt.mousePosition;
            _startSize = new Vector2(_targetElement.resolvedStyle.width, _targetElement.resolvedStyle.height);
            _eventTarget.CaptureMouse();
            style.opacity = 1f;
            style.scale = new StyleScale(new Vector3(1.1f, 1.1f, 1f));
            evt.StopPropagation();
        }

        private void OnMouseMove(MouseMoveEvent evt)
        {
            if (!_isDragging) return;
            Vector2 delta = evt.mousePosition - _startPosition;

            // Инверсия X для левого края: движение влево увеличивает ширину
            float newWidth = Mathf.Clamp(_startSize.x - delta.x, MIN_WIDTH, MAX_WIDTH);
            float newHeight = Mathf.Clamp(_startSize.y + delta.y, MIN_HEIGHT, MAX_HEIGHT);

            _targetElement.style.width = newWidth;
            _targetElement.style.height = newHeight;
            evt.StopPropagation();
        }

        private void OnMouseUp(MouseUpEvent evt) { if (evt.button != 0) return; EndDrag(); evt.StopPropagation(); }
        private void OnEventTargetLeave(MouseLeaveEvent evt) { }

        private void EndDrag()
        {
            if (!_isDragging) return;
            _isDragging = false;
            if (_eventTarget.HasMouseCapture()) _eventTarget.ReleaseMouse();
            style.opacity = 0.6f;
            style.scale = new StyleScale(new Vector3(1f, 1f, 1f));
        }

        public void Cleanup()
        {
            if (_isDragging && _eventTarget.HasMouseCapture()) _eventTarget.ReleaseMouse();
            _eventTarget.UnregisterCallback<MouseMoveEvent>(OnMouseMove, TrickleDown.TrickleDown);
            _eventTarget.UnregisterCallback<MouseUpEvent>(OnMouseUp, TrickleDown.TrickleDown);
            _eventTarget.UnregisterCallback<MouseLeaveEvent>(OnEventTargetLeave, TrickleDown.TrickleDown);
            UnregisterCallback<MouseDownEvent>(OnMouseDown, TrickleDown.TrickleDown);
            UnregisterCallback<MouseEnterEvent>(OnMouseEnter);
            UnregisterCallback<MouseLeaveEvent>(OnMouseLeave);
        }
    }

    #endregion
}