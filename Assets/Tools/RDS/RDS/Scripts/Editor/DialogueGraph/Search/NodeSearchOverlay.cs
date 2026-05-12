#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    //internal sealed class NodeSearchOverlay : VisualElement
    //{
    //    private readonly DialogueGraphView _graphView;
    //    private readonly NodeSearchController _controller;
    //    private readonly TextField _searchField;
    //    private readonly CharacterDragDropField _charField;
    //    private readonly Foldout _typeFoldout;
    //    private readonly VisualElement _navBar;
    //    private readonly Label _navLabel;
    //    private readonly Button _prevBtn, _nextBtn, _closeBtn;
    //    private readonly Dictionary<string, VisualElement> _overlayCache = new Dictionary<string, VisualElement>();
    //    private int _currentIndex = 0;
    //    private List<NodeSearchData> _matches = new List<NodeSearchData>();

    //    public NodeSearchOverlay(DialogueGraphView graphView, NodeSearchController controller)
    //    {
    //        _graphView = graphView;
    //        _controller = controller;

    //        style.position = Position.Absolute;
    //        style.top = 5; style.left = 5; style.right = 5;
    //        style.flexDirection = FlexDirection.Row;
    //        style.alignItems = Align.Center;
    //        style.backgroundColor = new Color(0.18f, 0.18f, 0.18f, 0.95f);
    //        style.borderTopLeftRadius = 6;
    //        style.borderTopRightRadius = 6;
    //        style.borderBottomLeftRadius = 6;
    //        style.borderBottomRightRadius = 6;
    //        style.paddingTop = 8; style.paddingBottom = 8; style.paddingLeft = 8; style.paddingRight = 8; ;

    //        // Filter Panel
    //        var filterPanel = new VisualElement { style = { flexDirection = FlexDirection.Row, marginBottom = 6 } };
    //        _searchField = new TextField { style = { flexGrow = 1, marginRight = 6 }, label = "🔍 Search" };
    //        _searchField.RegisterValueChangedCallback(e => _controller.OnTextChanged(e.newValue));
    //        filterPanel.Add(_searchField);

    //        _charField = new CharacterDragDropField { style = { flexGrow = 1, marginRight = 6 } };
    //        _charField.OnCharactersChanged += guids => _controller.OnCharacterFilterChanged(guids);
    //        filterPanel.Add(_charField);

    //        _typeFoldout = new Foldout { text = "🏷️ Node Types", style = { flexGrow = 1 } };
    //        var scroll = new ScrollView { style = { maxHeight = 120, flexDirection = FlexDirection.Row, flexWrap = Wrap.Wrap } };
    //        foreach (var type in SearchFilterEvaluator.AvailableNodeTypes)
    //        {
    //            var toggle = new Toggle(type.Name) { value = true, style = { width = 120, marginLeft = 4, marginRight = 4, marginBottom = 2 } };
    //            toggle.RegisterValueChangedCallback(e => _controller.OnTypeFilterChanged(type, e.newValue));
    //            scroll.Add(toggle);
    //        }
    //        _typeFoldout.Add(scroll);
    //        filterPanel.Add(_typeFoldout);
    //        Add(filterPanel);

    //        _navBar = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, justifyContent = Justify.Center } };
    //        _prevBtn = new Button(() => _controller.Navigate(-1)) { text = "◀", style = { width = 30, height = 24, marginRight = 10 } };
    //        _navLabel = new Label("0 / 0") { style = { fontSize = 12, color = Color.white, width = 60, unityTextAlign = TextAnchor.MiddleCenter } };
    //        _nextBtn = new Button(() => _controller.Navigate(1)) { text = "▶", style = { width = 30, height = 24, marginLeft = 10 } };
    //        _closeBtn = new Button(() => _controller.Close()) { text = "✕", style = { width = 24, height = 24, marginLeft = 20, backgroundColor = new Color(0.6f, 0.2f, 0.2f) } };

    //        _navBar.Add(_prevBtn); _navBar.Add(_navLabel); _navBar.Add(_nextBtn); _navBar.Add(_closeBtn);

    //        _navBar.style.display = DisplayStyle.None;
    //        Add(_navBar);
    //    }

    //    internal void UpdateResults(List<NodeSearchData> matches)
    //    {
    //        _matches = matches;
    //        _currentIndex = _matches.Count > 0 ? 0 : -1;

    //        UpdateNavBar();
    //        ApplyHighlights();

    //        if (_matches.Count > 0)
    //            _graphView.ScrollToNode(_matches[0].Guid);
    //    }

    //    internal void UpdateNavBar()
    //    {
    //        bool hasResults = _matches.Count > 0;

    //        _navBar.style.display = hasResults ? DisplayStyle.Flex : DisplayStyle.None;
    //        _navLabel.text = hasResults ? $"{_currentIndex + 1} / {_matches.Count}" : "0 / 0";

    //        _prevBtn.SetEnabled(_currentIndex > 0);
    //        _nextBtn.SetEnabled(_currentIndex < _matches.Count - 1);
    //    }

    //    internal void Navigate(int direction)
    //    {
    //        int next = _currentIndex + direction;

    //        if (next >= 0 && next < _matches.Count)
    //        {
    //            _currentIndex = next;
    //            UpdateNavBar();
    //            _graphView.ScrollToNode(_matches[_currentIndex].Guid);
    //        }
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
    //            overlay = new VisualElement();
    //            overlay.pickingMode = PickingMode.Ignore;

    //            overlay.style.position = Position.Absolute;
    //            overlay.style.left = 0; overlay.style.right = 0;
    //            overlay.style.top = 0; overlay.style.bottom = 0;
    //            overlay.style.backgroundColor = new Color(0f, 0.8f, 0f, 0.15f);

    //            overlay.style.borderTopColor = Color.green; overlay.style.borderTopWidth = 2;
    //            overlay.style.borderBottomColor = Color.green; overlay.style.borderBottomWidth = 2;
    //            overlay.style.borderLeftColor = Color.green; overlay.style.borderLeftWidth = 2;
    //            overlay.style.borderRightColor = Color.green; overlay.style.borderRightWidth = 2;

    //            node.Add(overlay);
    //            _overlayCache[node.GUID] = overlay;
    //        }
    //        return overlay;
    //    }

    //    internal void Clear()
    //    {
    //        foreach (var overlay in _overlayCache.Values)
    //            if (overlay.parent != null) overlay.parent.Remove(overlay);

    //        _overlayCache.Clear();
    //        _navBar.style.display = DisplayStyle.None;
    //    }
    //}
}
#endif