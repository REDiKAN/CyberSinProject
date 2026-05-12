#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    ///// <summary>
    ///// Окно поиска узлов, стилизованное под AlignSettingsWindow.
    ///// Автоматически применяет фильтры с debounce, подсвечивает совпадения и позволяет навигировать по ним.
    ///// </summary>
    //public class NodeSearchWindow : EditorWindow
    //{
    //    // State
    //    private DialogueGraphView _graphView;
    //    private readonly SearchCriteria _criteria = new SearchCriteria();
    //    private readonly List<NodeSearchData> _extractedData = new List<NodeSearchData>();
    //    private List<NodeSearchData> _matches = new List<NodeSearchData>();
    //    private int _currentIndex = -1;
    //    private double _lastSearchTime;
    //    private bool _isSearchPending;
    //    private const double DebounceMs = 0.2;

    //    // UI Elements
    //    private TextField _searchField;
    //    private CharacterDragDropField _charField;
    //    private Foldout _typeFoldout;
    //    private VisualElement _navBar;
    //    private Label _navLabel;
    //    private Button _prevBtn, _nextBtn;
    //    private readonly Dictionary<string, VisualElement> _overlayCache = new Dictionary<string, VisualElement>();
    //    private readonly Dictionary<Type, Toggle> _typeToggles = new Dictionary<Type, Toggle>();

    //    private static readonly Color AccentColor = new Color(0.35f, 0.65f, 0.9f);
    //    private static readonly Color OverlayColor = new Color(0f, 0.85f, 0f, 0.18f);

    //    public static void ShowWindow(DialogueGraphView graphView)
    //    {
    //        var existing = GetWindow<NodeSearchWindow>();
    //        if (existing._graphView == graphView)
    //        {
    //            existing.Focus();
    //            return;
    //        }

    //        var window = CreateInstance<NodeSearchWindow>();
    //        window._graphView = graphView;
    //        window.titleContent = new GUIContent("🔍 Search Nodes");
    //        window.minSize = new Vector2(340, 460);
    //        window.maxSize = new Vector2(340, 650);
    //        window.position = new Rect(Screen.width / 2f - 170, Screen.height / 2f - 200, 340, 460);

    //        window.ExtractAllNodes();
    //        window.ShowUtility();
    //        window.Initialize();
    //        window.ScheduleSearch();
    //    }

    //    private void Initialize()
    //    {
    //        var root = rootVisualElement;
    //        root.style.paddingTop = 10;
    //        root.style.paddingLeft = 10;
    //        root.style.paddingRight = 10;
    //        root.style.paddingBottom = 10;

    //        // Header
    //        var header = new Label("Search Nodes")
    //        {
    //            style = { fontSize = 14, unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 15, color = AccentColor }
    //        };
    //        root.Add(header);

    //        root.Add(new Spacer(8));

    //        // 1. Text Search
    //        var textLabel = new Label("Search Text") { style = { fontSize = 10, color = Color.gray, marginBottom = 4 } };
    //        root.Add(textLabel);
    //        _searchField = new TextField { tooltip = "Substring match across dialogue, options, and debug nodes" };
    //        _searchField.RegisterValueChangedCallback(e => { _criteria.SearchText = e.newValue; ScheduleSearch(); });
    //        root.Add(_searchField);

    //        root.Add(new Spacer(12));

    //        // 2. Character Filter
    //        var charLabel = new Label("Filter by Characters (Drag & Drop)") { style = { fontSize = 10, color = Color.gray, marginBottom = 4 } };
    //        root.Add(charLabel);
    //        _charField = new CharacterDragDropField { style = { minHeight = 40, backgroundColor = new Color(0.12f, 0.12f, 0.12f) } };
    //        _charField.OnCharactersChanged += guids =>
    //        {
    //            _criteria.CharacterGuids.Clear();
    //            if (guids != null) foreach (var g in guids) _criteria.CharacterGuids.Add(g);
    //            ScheduleSearch();
    //        };
    //        root.Add(_charField);

    //        root.Add(new Spacer(12));

    //        // 3. Node Types Filter
    //        _typeFoldout = new Foldout { text = "🏷️ Filter by Node Types", value = true };
    //        _typeFoldout.contentContainer.style.flexWrap = Wrap.Wrap;
    //        _typeFoldout.contentContainer.style.flexDirection = FlexDirection.Row;

    //        foreach (var type in SearchFilterEvaluator.AvailableNodeTypes)
    //        {
    //            var toggle = new Toggle(type.Name)
    //            {
    //                value = true,
    //                style = { width = 140, marginLeft = 4, marginRight = 4, marginBottom = 2 }
    //            };
    //            toggle.RegisterValueChangedCallback(e =>
    //            {
    //                if (e.newValue) _criteria.SelectedNodeTypes.Add(type);
    //                else _criteria.SelectedNodeTypes.Remove(type);
    //                ScheduleSearch();
    //            });
    //            _typeToggles[type] = toggle;
    //            _typeFoldout.Add(toggle);
    //        }
    //        root.Add(_typeFoldout);

    //        root.Add(new Spacer(15));

    //        // Navigation Bar
    //        _navBar = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, justifyContent = Justify.Center, backgroundColor = new Color(0.15f, 0.15f, 0.15f), padding = 6, borderRadius = 6 } };
    //        _prevBtn = new Button(() => Navigate(-1)) { text = "◀", style = { width = 36, height = 26, marginRight = 8, backgroundColor = new Color(0.25f, 0.25f, 0.25f) } };
    //        _navLabel = new Label("0 / 0") { style = { fontSize = 12, color = Color.white, width = 70, unityTextAlign = TextAnchor.MiddleCenter } };
    //        _nextBtn = new Button(() => Navigate(1)) { text = "▶", style = { width = 36, height = 26, marginLeft = 8, backgroundColor = new Color(0.25f, 0.25f, 0.25f) } };
    //        _navBar.Add(_prevBtn);
    //        _navBar.Add(_navLabel);
    //        _navBar.Add(_nextBtn);
    //        root.Add(_navBar);

    //        root.Add(new Spacer(10));

    //        // Help Box
    //        var helpBox = new HelpBox(
    //            "Results apply automatically. Click arrows to jump between highlighted nodes. Press '✕' to clear highlights and close.",
    //            HelpBoxMessageType.Info
    //        )
    //        { style = { fontSize = 10, marginBottom = 5 } };
    //        root.Add(helpBox);

    //        // Close Button
    //        var closeBtn = new Button(CloseSearch) { text = "✕ Close Search" };
    //        closeBtn.style.marginTop = 8;
    //        closeBtn.style.backgroundColor = new Color(0.5f, 0.2f, 0.2f);
    //        closeBtn.style.color = Color.white;
    //        root.Add(closeBtn);

    //        EditorApplication.update += OnEditorUpdate;
    //        UpdateNavBar();
    //    }

    //    private void ScheduleSearch()
    //    {
    //        _lastSearchTime = EditorApplication.timeSinceStartup;
    //        _isSearchPending = true;
    //    }

    //    private void OnEditorUpdate()
    //    {
    //        if (!_isSearchPending) return;
    //        if (EditorApplication.timeSinceStartup - _lastSearchTime < DebounceMs) return;

    //        _isSearchPending = false;
    //        RunSearch();
    //    }

    //    private void RunSearch()
    //    {
    //        if (_graphView == null || _graphView.parent == null) { CloseSearch(); return; }

    //        var results = new List<NodeSearchData>();
    //        foreach (var data in _extractedData)
    //        {
    //            if (SearchFilterEvaluator.IsMatch(in data, in _criteria))
    //                results.Add(data);
    //        }

    //        _matches = results;
    //        _currentIndex = _matches.Count > 0 ? 0 : -1;
    //        UpdateNavBar();
    //        ApplyHighlights();

    //        if (_matches.Count > 0)
    //            _graphView.ScrollToNode(_matches[0].Guid);
    //    }

    //    private void Navigate(int direction)
    //    {
    //        if (_matches.Count == 0) return;
    //        int next = _currentIndex + direction;
    //        if (next >= 0 && next < _matches.Count)
    //        {
    //            _currentIndex = next;
    //            UpdateNavBar();
    //            _graphView.ScrollToNode(_matches[_currentIndex].Guid);
    //        }
    //    }

    //    private void UpdateNavBar()
    //    {
    //        bool hasResults = _matches.Count > 0;
    //        _navLabel.text = hasResults ? $"{_currentIndex + 1} / {_matches.Count}" : "0 / 0";
    //        _prevBtn.SetEnabled(_currentIndex > 0);
    //        _nextBtn.SetEnabled(_currentIndex < _matches.Count - 1);
    //        _navLabel.style.color = hasResults ? Color.white : Color.gray;
    //    }

    //    private void ApplyHighlights()
    //    {
    //        var matchGuids = new HashSet<string>(_matches.Select(m => m.Guid));
    //        foreach (var element in _graphView.nodes)
    //        {
    //            if (element is BaseNode bNode)
    //            {
    //                var overlay = GetOrCreateOverlay(bNode);
    //                overlay.style.display = matchGuids.Contains(bNode.GUID) ? DisplayStyle.Flex : DisplayStyle.None;
    //            }
    //        }
    //    }

    //    private VisualElement GetOrCreateOverlay(BaseNode node)
    //    {
    //        if (!_overlayCache.TryGetValue(node.GUID, out var overlay))
    //        {
    //            overlay = new VisualElement
    //            {
    //                style = {
    //                    position = Position.Absolute, left = 0, right = 0, top = 0, bottom = 0,
    //                    backgroundColor = new StyleColor(OverlayColor),
    //                    borderTopWidth = 2, borderTopColor = Color.green,
    //                    borderBottomWidth = 2, borderBottomColor = Color.green,
    //                    borderLeftWidth = 2, borderLeftColor = Color.green,
    //                    borderRightWidth = 2, borderRightColor = Color.green,
    //                    pickingMode = PickingMode.Ignore
    //                }
    //            };
    //            node.Add(overlay);
    //            _overlayCache[node.GUID] = overlay;
    //        }
    //        return overlay;
    //    }

    //    private void CloseSearch()
    //    {
    //        foreach (var overlay in _overlayCache.Values)
    //            if (overlay.parent != null) overlay.parent.Remove(overlay);
    //        _overlayCache.Clear();
    //        _charField.Clear();
    //        _searchField.value = string.Empty;
    //        _criteria.SearchText = string.Empty;
    //        _criteria.CharacterGuids.Clear();
    //        _criteria.SelectedNodeTypes.Clear();
    //        foreach (var t in _typeToggles.Values) t.SetValueWithoutNotify(true);
    //        _criteria.SelectedNodeTypes.UnionWith(SearchFilterEvaluator.AvailableNodeTypes);

    //        EditorApplication.update -= OnEditorUpdate;
    //        Close();
    //    }

    //    private void ExtractAllNodes()
    //    {
    //        _extractedData.Clear();
    //        if (_graphView == null) return;
    //        foreach (var element in _graphView.nodes)
    //        {
    //            if (element is BaseNode node && !string.IsNullOrEmpty(node.GUID))
    //                _extractedData.Add(SearchFilterEvaluator.ExtractFromNode(node));
    //        }
    //    }

    //    private void OnDisable()
    //    {
    //        EditorApplication.update -= OnEditorUpdate;
    //        // Очистка при закрытии окна
    //        foreach (var overlay in _overlayCache.Values)
    //            if (overlay.parent != null) overlay.parent.Remove(overlay);
    //        _overlayCache.Clear();
    //    }

    //    private class Spacer : VisualElement
    //    {
    //        public Spacer(float height) { style.height = height; }
    //    }
    //}
}
#endif