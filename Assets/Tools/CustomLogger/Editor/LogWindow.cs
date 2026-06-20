using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace CustomLogger.Editor
{
    /// <summary>
    /// Main Custom Logger EditorWindow (UI Toolkit).
    ///
    /// Layout (top → bottom):
    ///   Toolbar   — Clear / Save / Collapse / PauseOnError / Search
    ///   FilterBar — Level toggles (dynamic) + Source tag toggles (dynamic)
    ///   TwoPaneSplitView:
    ///     Top  → ListView (virtualised, makeItem/bindItem)
    ///     Bot  → Details panel (full message, stack trace, buttons)
    /// </summary>
    public sealed class LogWindow : EditorWindow
    {
        // ------------------------------------------------------------------ //
        // Static API consumed by EditorBridge
        // ------------------------------------------------------------------ //

        private static LogWindow _instance;

        [MenuItem("Window/Custom Logger %#l")]
        public static void Open()
        {
            _instance = GetWindow<LogWindow>();
            _instance.titleContent = new GUIContent("Custom Logger");
            _instance.minSize = new Vector2(640, 420);
        }

        // ------------------------------------------------------------------ //
        // UI references
        // ------------------------------------------------------------------ //

        private ListView   _listView;
        private TextField  _searchField;
        private Toggle     _collapseToggle;
        private Toggle     _sortByLevelToggle;
        private Toggle     _pauseToggle;
        private Label      _detailMessage;
        
        // ИСПРАВЛЕНО: Вместо Label храним ссылку непосредственно на ScrollView стектрейса
        private ScrollView _stackTraceScroll;
        
        private Button     _copyStackBtn;
        private Button     _openScriptBtn;

        // ------------------------------------------------------------------ //
        // State
        // ------------------------------------------------------------------ //

        private readonly LogFilter _filter = new LogFilter();
        private readonly Dictionary<CustomLevel, Toggle> _levelToggleMap = new Dictionary<CustomLevel, Toggle>();
        private double             _lastSearchChangeTime;
        private bool               _searchDirty;
        private LogEntry           _selectedEntry;

        // ------------------------------------------------------------------ //
        // Lifecycle
        // ------------------------------------------------------------------ //

        private void OnEnable()
        {
            EditorConsoleImporter.ImportExistingLogs();
            _instance = this;
            LogCore.OnLogsUpdated += HandleLogsUpdated;
            EditorApplication.update += OnEditorUpdate;
        }

        private void OnDisable()
        {
            LogCore.OnLogsUpdated -= HandleLogsUpdated;
            EditorApplication.update -= OnEditorUpdate;

            if (_instance == this)
                _instance = null;
        }

        // ------------------------------------------------------------------ //
        // CreateGUI — wires up the entire window
        // ------------------------------------------------------------------ //

        public void CreateGUI()
        {
            var root = rootVisualElement;
            root.style.flexDirection = FlexDirection.Column;

            // Load UXML
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                "Assets/Tools/CustomLogger/UI/LogWindow.uxml");
            if (uxml == null)
            {
                uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                    "Assets/CustomLogger/UI/LogWindow.uxml");
            }

            if (uxml != null)
                uxml.CloneTree(root);

            // Stylesheet is referenced in UXML, but ensure it's loaded
            var uss = AssetDatabase.LoadAssetAtPath<StyleSheet>(
                "Assets/Tools/CustomLogger/UI/LogWindow.uss");
            if (uss == null)
            {
                uss = AssetDatabase.LoadAssetAtPath<StyleSheet>(
                    "Assets/CustomLogger/UI/LogWindow.uss");
            }

            if (uss != null)
                root.styleSheets.Add(uss);

            // Register global keyboard handler for Ctrl+C
            root.RegisterCallback<KeyDownEvent>(OnKeyDown);

            // ---- Query UI elements from UXML --------------------------------- //
            var clearBtn = root.Q<Button>("clearBtn");
            var saveBtn  = root.Q<Button>("saveBtn");
            var configBtn = root.Q<Button>("configBtn");
            _collapseToggle    = root.Q<Toggle>("collapseToggle");
            _sortByLevelToggle = root.Q<Toggle>("sortByLevelToggle");
            _pauseToggle       = root.Q<Toggle>("pauseToggle");
            _searchField       = root.Q<TextField>("searchField");

            // Toolbar callbacks
            if (clearBtn != null) clearBtn.clicked += OnClear;
            if (saveBtn != null)  saveBtn.clicked += OnSave;
            if (configBtn != null) configBtn.clicked += OnOpenConfig;

            if (_collapseToggle != null)
                _collapseToggle.RegisterValueChangedCallback(evt => RebuildAndRefresh());

            if (_sortByLevelToggle != null)
            {
                var config = LogConfig.Instance;
                if (config != null)
                {
                    _sortByLevelToggle.SetValueWithoutNotify(config.SortByLevel);
                    _sortByLevelToggle.RegisterValueChangedCallback(evt =>
                    {
                        config.SortByLevel = evt.newValue;
                        RebuildAndRefresh();
                    });
                }
            }

            if (_pauseToggle != null)
            {
                var config = LogConfig.Instance;
                if (config != null)
                {
                    _pauseToggle.SetValueWithoutNotify(config.PauseOnError);
                    _pauseToggle.RegisterValueChangedCallback(evt => config.PauseOnError = evt.newValue);
                }
            }

            if (_searchField != null)
                _searchField.RegisterValueChangedCallback(evt =>
                {
                    _filter.SearchText = evt.newValue;
                    _lastSearchChangeTime = EditorApplication.timeSinceStartup;
                    _searchDirty = true;
                });

            // ---- Build dynamic level toggles ------------------------------- //
            var levelToggles = root.Q<VisualElement>("levelToggles");
            if (levelToggles != null)
            {
                levelToggles.Clear();
                _levelToggleMap.Clear();
                bool first = true;
                foreach (CustomLevel level in Enum.GetValues(typeof(CustomLevel)))
                {
                    // Add separator before each toggle except the first
                    if (!first)
                    {
                        var separator = new VisualElement();
                        separator.style.width = 1;
                        separator.style.height = 20;
                        separator.style.backgroundColor = new Color(1, 1, 1, 0.2f);
                        separator.style.marginLeft = 0;
                        separator.style.marginRight = 8;
                        levelToggles.Add(separator);
                    }
                    first = false;

                    var lvl    = level; // capture for closure
                    var toggle = new Toggle { label = level.ToString(), value = false };
                    toggle.name = $"levelToggle_{level.ToString().ToLower()}";
                    toggle.AddToClassList("cul-level-toggle");
                    toggle.AddToClassList($"cul-level-toggle--{level.ToString().ToLower()}");
                    toggle.RegisterValueChangedCallback(evt =>
                    {
                        if (evt.newValue) _filter.ActiveLevels.Add(lvl);
                        else              _filter.ActiveLevels.Remove(lvl);
                        RebuildAndRefresh();
                    });
                    levelToggles.Add(toggle);
                    _levelToggleMap[level] = toggle;
                }
            }

            // ---- Create TwoPaneSplitView programmatically -------------------- //
            var splitViewContainer = root.Q<VisualElement>("splitViewContainer");
            if (splitViewContainer != null)
            {
                splitViewContainer.Clear();
                
                // Create split view
                var splitView = new TwoPaneSplitView(1, 140f, TwoPaneSplitViewOrientation.Vertical);
                splitView.style.flexGrow = 1;
                splitView.style.flexShrink = 1;
                splitView.style.minHeight = 0;

                splitView.RegisterCallback<GeometryChangedEvent>(evt =>
                {
                    if (evt.oldRect.width == 0 && evt.newRect.width > 0)
                    {
                        splitView.schedule.Execute(() =>
                        {
                            if (splitView.fixedPane != null)
                            {
                                splitView.fixedPane.style.height = 140f;
                            }
                        }).StartingIn(30); // Задержка в 30 миллисекунд (безопасный буфер)
                    }
                });

                // -- ListView --
                _listView = new ListView
                {
                    itemsSource    = LogCore.ViewLogs,
                    makeItem       = MakeLogItem,
                    bindItem       = BindLogItem,
                    selectionType  = SelectionType.Multiple,
                    reorderable    = false,
                    virtualizationMethod = CollectionVirtualizationMethod.DynamicHeight,
                };
                _listView.AddToClassList("cul-log-list");
                _listView.selectionChanged += OnSelectionChanged;
                _listView.RegisterCallback<MouseDownEvent>(OnLogItemDoubleClick, TrickleDown.TrickleDown);
                splitView.Add(_listView);

                // -- Details panel --
                var details = new VisualElement();
                details.AddToClassList("cul-details");

                _detailMessage = new Label();
                _detailMessage.AddToClassList("cul-detail-message");
                _detailMessage.style.whiteSpace = WhiteSpace.Normal;

                // ИСПРАВЛЕНО: Создаем контейнер прокрутки стектрейса, не вкладывая туда статический Label
                _stackTraceScroll = new ScrollView();
                _stackTraceScroll.AddToClassList("cul-detail-stack-scroll");

                var btnRow    = new VisualElement();
                btnRow.AddToClassList("cul-btn-row");
                _copyStackBtn  = new Button(OnCopyStack)  { text = "Copy StackTrace" };
                _openScriptBtn = new Button(OnOpenScript) { text = "Open Script"     };
                _openScriptBtn.SetEnabled(false);
                btnRow.Add(_copyStackBtn);
                btnRow.Add(_openScriptBtn);

                details.Add(_detailMessage);
                details.Add(_stackTraceScroll);
                details.Add(btnRow);
                splitView.Add(details);

                // Add split view to container
                splitViewContainer.Add(splitView);
            }

            // Initial population
            RebuildAndRefresh();
        }

        // ------------------------------------------------------------------ //
        // makeItem / bindItem
        // ------------------------------------------------------------------ //

        private static VisualElement MakeLogItem()
        {
            var root = new VisualElement();
            root.AddToClassList("cul-log-item");

            var row = new VisualElement();
            row.AddToClassList("cul-log-row");

            // Column 1: Timestamp
            var ts = new Label();
            ts.name = "ts";
            ts.AddToClassList("cul-col-ts");

            // Column 2: Source Tags
            var tag = new Label();
            tag.name = "tag";
            tag.AddToClassList("cul-col-tag");
            tag.style.color = Color.white;  // Default white, will be overridden by inline style

            // Column 3: Log Level
            var level = new Label();
            level.name = "level";
            level.AddToClassList("cul-col-level");

            // Column 4: Message
            var msg = new Label();
            msg.name = "msg";
            msg.AddToClassList("cul-col-msg");

            // Column 5: Collapse count (right-aligned)
            var badge = new Label();
            badge.name = "badge";
            badge.AddToClassList("cul-col-badge");

            row.Add(ts);
            row.Add(tag);
            row.Add(level);
            row.Add(msg);
            row.Add(badge);
            root.Add(row);

            return root;
        }

        private void BindLogItem(VisualElement element, int index)
        {
            var logs = LogCore.ViewLogs;
            if (index < 0 || index >= logs.Count) return;

            var entry = logs[index];
            element.userData = entry;  // Store entry for callbacks

            var ts    = element.Q<Label>("ts");
            var tag   = element.Q<Label>("tag");
            var level = element.Q<Label>("level");
            var msg   = element.Q<Label>("msg");
            var badge = element.Q<Label>("badge");

            // Column 1: Timestamp
            if (ts != null) 
                ts.text = entry.Timestamp;
            
            // Column 2: Source Tags (with color from SourceRule)
            if (tag != null)
            {
                tag.text = entry.SourceTag;
                tag.style.color = entry.SourceColor;
            }
            
            // Column 3: Log Level
            if (level != null)
            {
                level.text = entry.CustomLevel.ToString();
            }
            
            // Column 4: Message (without duplication)
            if (msg != null) 
                msg.text = entry.Message;

            // Column 5: Collapse count (right-aligned)
            if (badge != null)
            {
                bool showBadge = entry.CollapseCount > 1;
                badge.text = showBadge ? entry.CollapseCount.ToString() : string.Empty;
                badge.style.display = showBadge ? DisplayStyle.Flex : DisplayStyle.None;
            }

            // Apply level-specific styling
            element.RemoveFromClassList("cul-entry--error");
            element.RemoveFromClassList("cul-entry--warn");
            element.RemoveFromClassList("cul-entry--success");
            element.RemoveFromClassList("cul-entry--log");
            element.RemoveFromClassList("cul-entry--slog");

            switch (entry.CustomLevel)
            {
                case CustomLevel.Error:   element.AddToClassList("cul-entry--error");   break;
                case CustomLevel.Warn:    element.AddToClassList("cul-entry--warn");    break;
                case CustomLevel.Success: element.AddToClassList("cul-entry--success"); break;
                case CustomLevel.SLog:    element.AddToClassList("cul-entry--slog");    break;
                default:                  element.AddToClassList("cul-entry--log");     break;
            }
        }

        // ------------------------------------------------------------------ //
        // Event handlers
        // ------------------------------------------------------------------ //

        private void HandleLogsUpdated()
        {
            RebuildAndRefresh();
            ScrollToBottom();
        }

        private void OnEditorUpdate()
        {
            // Apply deferred search after debounce delay.
            if (_searchDirty)
            {
                var config = LogConfig.Instance;
                double debounce = config != null ? config.SearchDebounceMs / 1000.0 : 0.25;

                if (EditorApplication.timeSinceStartup - _lastSearchChangeTime >= debounce)
                {
                    _searchDirty = false;
                    RebuildAndRefresh();
                }
            }
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            // Handle Ctrl+C to copy log messages with formatting
            if (evt.ctrlKey && evt.keyCode == KeyCode.C)
            {
                var selectedIndices = _listView.selectedIndices;
                if (selectedIndices.Count() > 0)
                {
                    var sb = new StringBuilder();
                    foreach (int index in selectedIndices)
                    {
                        if (index >= 0 && index < LogCore.ViewLogs.Count)
                        {
                            var entry = LogCore.ViewLogs[index];
                            
                            // Format: [Tag] [Level] Message
                            sb.Append($"[{entry.SourceTag}] [{entry.CustomLevel}] {entry.Message}");
                            
                            // Add first line of stack trace if available
                            if (!string.IsNullOrEmpty(entry.StackTrace))
                            {
                                var lines = entry.StackTrace.Split('\n');
                                if (lines.Length > 0 && !string.IsNullOrEmpty(lines[0]))
                                {
                                    sb.Append($" >>> {lines[0].Trim()}");
                                }
                            }
                            
                            sb.AppendLine();
                        }
                    }
                    EditorGUIUtility.systemCopyBuffer = sb.ToString();
                    evt.StopPropagation();
                }
            }
        }

        private void OnSelectionChanged(IEnumerable<object> items)
        {
            // Update _selectedEntry to the first selected item for detail panel
            foreach (var item in items)
            {
                if (item is LogEntry entry)
                {
                    _selectedEntry = entry;
                    UpdateDetailsPanel(entry);
                    return;
                }
            }
        }

        private void OnClear()
        {
            _selectedEntry = null;
            UpdateDetailsPanel(null);
            LogCore.Clear();
        }

        private void OnSave()
        {
            string path = EditorUtility.SaveFilePanel(
                "Export Logs", "", "CUL_Logs", "json");

            if (string.IsNullOrEmpty(path)) return;

            bool json = path.EndsWith(".json", StringComparison.OrdinalIgnoreCase);
            LogExporter.Export(LogCore.ViewLogs, path,
                json ? ExportFormat.Json : ExportFormat.Txt);
        }

        private void OnCopyStack()
        {
            if (_selectedEntry != null)
                EditorGUIUtility.systemCopyBuffer = _selectedEntry.StackTrace ?? string.Empty;
        }

        private void OnLogItemDoubleClick(MouseDownEvent evt)
        {
            if (evt.clickCount == 2)
            {
                // Traverse up the parent hierarchy to find the element with userData
                var element = evt.target as VisualElement;
                while (element != null && (element.userData == null || !(element.userData is LogEntry)))
                {
                    element = element.parent;
                }

                if (element?.userData is LogEntry entry)
                {
                    _selectedEntry = entry;
                    OnOpenScript();
                    evt.StopPropagation();
                }
            }
        }

        private void OnOpenScript()
        {
            if (_selectedEntry == null || string.IsNullOrEmpty(_selectedEntry.FilePath)) return;

            var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(_selectedEntry.FilePath);
            if (asset != null)
                AssetDatabase.OpenAsset(asset, _selectedEntry.LineNumber);
            else
                Debug.LogWarning($"[CUL] Cannot locate asset at: {_selectedEntry.FilePath}");
        }
        
        private void OnOpenConfig()
        {
            var config = LogConfig.Instance;
    
            if (config == null)
            {
                config = AssetDatabase.LoadAssetAtPath<LogConfig>(
                    "Assets/Tools/CustomLogger/Resources/CULLogConfig.asset");
            }
            if (config == null)
            {
                config = AssetDatabase.LoadAssetAtPath<LogConfig>(
                    "Assets/CustomLogger/Resources/CULLogConfig.asset");
            }

            if (config != null)
            {
                Selection.activeObject = config;
                EditorGUIUtility.PingObject(config);
            }
            else
            {
                Debug.LogWarning("[CUL] CULLogConfig.asset не найден! Создайте через Assets → Create → Custom Logger → Log Config.");
            }
        }

        // ------------------------------------------------------------------ //
        // Helpers
        // ------------------------------------------------------------------ //

        private void RebuildAndRefresh()
        {
            var config = LogConfig.Instance;
            var sorter = config != null && config.SortByLevel ? (IComparer<LogEntry>)SemanticLogSorter.Default : LogSorter.Default;
            LogCore.RebuildViewLogs(_filter.Match, sorter);
            _listView?.RefreshItems();
            UpdateLevelToggleCounts();
        }

        private void ScrollToBottom()
        {
            if (_listView == null)
                return;

            int count = LogCore.ViewLogs.Count;
            if (count <= 0)
                return;

            _listView.ScrollToItem(count - 1);
        }

        private void UpdateLevelToggleCounts()
        {
            if (_levelToggleMap.Count == 0)
                return;

            var levelCounts = new Dictionary<CustomLevel, int>();
            foreach (var entry in LogCore.RawLogs)
            {
                if (entry == null)
                    continue;

                levelCounts.TryGetValue(entry.CustomLevel, out int value);
                levelCounts[entry.CustomLevel] = value + entry.CollapseCount;
            }

            foreach (CustomLevel level in Enum.GetValues(typeof(CustomLevel)))
            {
                if (_levelToggleMap.TryGetValue(level, out var toggle))
                {
                    var count = levelCounts.TryGetValue(level, out int value) ? value : 0;
                    toggle.text = count.ToString();
                }
            }
        }

        private void UpdateDetailsPanel(LogEntry entry)
        {
            if (entry == null)
            {
                if (_detailMessage      != null) _detailMessage.text    = string.Empty;
                if (_stackTraceScroll   != null) _stackTraceScroll.Clear();
                _openScriptBtn?.SetEnabled(false);
                return;
            }

            if (_detailMessage != null)
                _detailMessage.text = $"[{entry.SourceTag}] [{entry.CustomLevel}]  {entry.Message}";

            // ИСПРАВЛЕНО: Вместо прямой записи строки вызываем наш парсер для ScrollView
            PopulateStackTrace(_stackTraceScroll, entry.StackTrace);

            _openScriptBtn?.SetEnabled(!string.IsNullOrEmpty(entry.FilePath));
        }

        // НОВОЕ: Метод парсит стек построчно и создает интерактивные строки-гиперссылки
        private void PopulateStackTrace(ScrollView scrollView, string stackTrace)
        {
            if (scrollView == null) return;
            scrollView.Clear();

            if (string.IsNullOrEmpty(stackTrace))
                return;

            // Регулярные выражения для поиска путей к файлам и строк в стеке
            var fileLineParser = new Regex(@"in (.+\.cs):(\d+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
            var unityStyleParser = new Regex(@"\((Assets/.+\.cs):(\d+)\)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

            string[] lines = stackTrace.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string line in lines)
            {
                var lineLabel = new Label(line.Trim());
                lineLabel.AddToClassList("cul-stack-line");
                lineLabel.style.whiteSpace = WhiteSpace.Normal;

                string filePath = string.Empty;
                int lineNumber = 0;
                bool isLink = false;

                var match = fileLineParser.Match(line);
                if (match.Success)
                {
                    filePath = match.Groups[1].Value;
                    int.TryParse(match.Groups[2].Value, out lineNumber);
                    isLink = true;
                }
                else
                {
                    match = unityStyleParser.Match(line);
                    if (match.Success)
                    {
                        filePath = match.Groups[1].Value;
                        int.TryParse(match.Groups[2].Value, out lineNumber);
                        isLink = true;
                    }
                }

                if (isLink && !string.IsNullOrEmpty(filePath))
                {
                    string absolutePath = Path.GetFullPath(filePath);
                    if (File.Exists(absolutePath))
                    {
                        lineLabel.AddToClassList("cul-stack-line--link");
                        lineLabel.RegisterCallback<ClickEvent>(evt =>
                        {
                            UnityEditorInternal.InternalEditorUtility.OpenFileAtLineExternal(absolutePath, lineNumber);
                        });
                    }
                }

                scrollView.Add(lineLabel);
            }
        }
    }
}