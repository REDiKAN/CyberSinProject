using UnityEditor.Experimental.GraphView;
using System.Collections.Generic;
using UnityEngine.UIElements;
using UnityEditor.UIElements;
using DialogueSystem.Editor;
using UnityEngine;
using System.Linq;
using UnityEditor;
using System;

public class DialogueGraphView : GraphView
{
    public readonly Vector2 DefaultNodeSize = new Vector2(250, 300);
    public Blackboard Blackboard;
    public List<ExposedProperty> ExposedProperties = new List<ExposedProperty>();
    public List<IntExposedProperty> IntExposedProperties = new List<IntExposedProperty>();
    public List<StringExposedProperty> StringExposedProperties = new List<StringExposedProperty>();
    private VisualElement[] BlackboardSections;
    private EditorWindow editorWindow;
    private NodeSearchWindow searchWindow;
    public bool _hasUnsavedChangesWithoutFile = false;
    public bool _unsavedChangesWarningShown = false;
    private VisualElement _highlightedNode;
    private StyleColor _originalNodeBgColor;
    private string _baseCharacterGuid;
    private VisualElement _customBackground;
    private GridBackground _gridBackground;
    public TextEditorModalWindow _activeTextEditorWindow;
    private Port _draggedOutputPort;
    private Vector2 _dragReleasePosition;
    private bool _isBlackboardVisible;
    public GraphViewTextLOD _textLodController;

    private VisualElement _editorClickMask;
    public DialogueContainer containerCache { get; set; }
    public UndoManager undoManager;

    private BlackboardSection IntSection;
    private BlackboardSection StringSection;

    public string BaseCharacterGuid
    {
        get => _baseCharacterGuid;
        set
        {
            if (_baseCharacterGuid != value)
            {
                _baseCharacterGuid = value;
                OnBaseCharacterChanged();
            }
        }
    }

    public DialogueGraphView(EditorWindow editorWindow)
    {
        this.editorWindow = editorWindow;
        styleSheets.Add(RdsEditorAssetLoader.LoadStyleSheet("DialogueGraph"));

        this.focusable = true;

        this.AddManipulator(new SafeZoomManipulator(this));
        this.AddManipulator(new ContentDragger());
        this.AddManipulator(new SelectionDragger());
        this.AddManipulator(new RectangleSelector());

        undoManager = new UndoManager(this);

        _textLodController = new GraphViewTextLOD(this);

        _gridBackground = new GridBackground();
        _customBackground = new VisualElement();
        _customBackground.StretchToParentSize();

        Insert(0, _gridBackground);
        _gridBackground.StretchToParentSize();

        AddElement(NodeFactory.CreateEntryNode(new Vector2(100, 200)));
        AddSearchWindow();
        this.RegisterCallback<PointerDownEvent>(OnPortPointerDown, TrickleDown.TrickleDown);
        GenerateBlackBoard();
        this.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
        RegisterCallback<KeyDownEvent>(OnGlobalKeyDown);

        this.graphViewChanged += OnGraphViewChanged;

#if UNITY_EDITOR
        this.AddManipulator(new DialogueSystem.Editor.KeyboardPanManipulator(
            this,
            () => LoadKeyboardPanStep(),
            () => IsKeyboardNavigationBlocked(),
            () => LoadKeyboardPanInterval()
        ));
#endif
        EnsureGridIsVisible();

        this.RegisterCallback<DetachFromPanelEvent>(OnGraphViewDetach);
        this.RegisterCallback<PointerDownEvent>(OnPointerDownDeleteEdge, TrickleDown.TrickleDown);
    }

    private void OnGraphViewDetach(DetachFromPanelEvent evt)
        => _textLodController?.Cleanup();

    public void Align(AlignSettings settings = null)
    {
        DialogueNodeAligner.Align(this, settings);
        MarkUnsavedChangeWithoutFile();

        Debug.Log("[Align] Nodes aligned successfully");
    }

    private bool IsDialogueFileLoaded()
    {
        var assetField = this.parent?.parent?.Q<ObjectField>("Dialogue File");
        return assetField != null && assetField.value != null;
    }


    #region Quick Edge Deletion (Ctrl+RightClick)

    /// <summary>
    /// Обрабатывает комбинацию Ctrl+ПКМ для быстрого удаления связи между узлами.
    /// Вызывается на этапе TrickleDown для перехвата события до обработки другими манипуляторами.
    /// </summary>
    /// <param name="evt">Событие PointerDownEvent от UI Toolkit.</param>
    private void OnPointerDownDeleteEdge(PointerDownEvent evt)
    {
        if (!(evt.ctrlKey || evt.commandKey) || evt.button != 0) return;

        var edge = FindEdgeUnderPointer(evt.target as VisualElement);
        if (edge == null || edge.parent == null)
            return;

        if (undoManager == null)
            return;

        var command = new DeleteEdgeCommand(this, edge);
        undoManager.ExecuteCommand(command);

        MarkUnsavedChangeWithoutFile();

        evt.StopPropagation();
    }

    /// <summary>
    /// Рекурсивно обходит иерархию VisualElement для поиска Edge под курсором.
    /// Алгоритм ограничен 5 уровнями вложенности для гарантии производительности (< 0.01ms).
    /// </summary>
    /// <param name="element">Исходный элемент, по которому был клик (обычно Port или VisualElement внутри Edge).</param>
    /// <returns>Найденный Edge или null, если не найден в пределах лимита глубины.</returns>
    private Edge FindEdgeUnderPointer(VisualElement element)
    {
        const int MAX_DEPTH = 5;
        int depth = 0;

        while (element != null && depth < MAX_DEPTH)
        {
            if (element is Edge foundEdge)
                return foundEdge;

            element = element.parent;
            depth++;
        }

        return null;
    }

    #endregion
    public static void UpdateTextLODSettingsForAllInstances()
    {
        var settings = LoadDialogueSettingsStatic();
        if (settings == null) return;

        var graphWindows = Resources.FindObjectsOfTypeAll<DialogueGraph>();
        foreach (var window in graphWindows)
        {
            if (window?.graphView?._textLodController != null)
            {
                if (settings.UI.EnableTextLOD)
                {
                    window.graphView._textLodController.SetThresholds(settings.UI.TextLODHideThreshold, settings.UI.TextLODShowThreshold);
                    window.graphView._textLodController.SetEnabled(true);
                }
                else
                    window.graphView._textLodController.SetEnabled(false);
            }
        }
    }

#if UNITY_EDITOR
    private float LoadKeyboardPanStep()
    {
        var settings = LoadDialogueSettings();
        return settings?.UI.KeyboardPanStep ?? 50f;
    }

    private float LoadKeyboardPanInterval()
    {
        var settings = LoadDialogueSettings();
        return settings?.UI.KeyboardPanRepeatInterval ?? 0.015f;
    }

    private bool IsKeyboardNavigationBlocked()
    {
        if (_activeTextEditorWindow != null) return true;

        var focused = this.panel?.focusController.focusedElement;

        VisualElement current = focused as VisualElement;
        while (current != null)
        {
            if (current is TextField || current is DropdownField)
                return true;
            current = current.parent;
        }
        return false;
    }
#endif

    /// <summary>
    /// Открывает панель поиска и навигации по узлам.
    /// </summary>
    public void ShowSearchOverlay()
    {
        //if (_searchController == null)
        //    _searchController = new NodeSearchController(this);

        //_searchController.Show();
    }

    private static DialogueSettingsData LoadDialogueSettingsStatic()
    {
        var guids = UnityEditor.AssetDatabase.FindAssets("t:DialogueSettingsData");
        if (guids.Length > 0)
        {
            var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
            return UnityEditor.AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(path);
        }
        return null;
    }

    public void EnsureGridIsVisible()
    {
        var settings = LoadDialogueSettings();
        if (settings == null) return;

        if (settings.UI.UseCustomBackgroundColor)
        {
            _gridBackground.AddToClassList("grid-visible");

            if (_gridBackground.parent == null)
            {
                Insert(1, _gridBackground);
                _gridBackground.StretchToParentSize();
            }

        }
    }

    private GraphViewChange OnGraphViewChanged(GraphViewChange change)
    {
        if (change.edgesToCreate != null)
        {
            var edgesToRemove = new List<Edge>();
            var edgesToAdd = new List<Edge>();
            foreach (var edge in change.edgesToCreate.ToList())
            {
                if (edge.input == null || edge.output == null)
                    continue;

                Port trueOutput = null;
                Port trueInput = null;

                if (edge.output.direction == Direction.Output && edge.input.direction == Direction.Input)
                {
                    trueOutput = edge.output;
                    trueInput = edge.input;
                }
                else if (edge.output.direction == Direction.Input && edge.input.direction == Direction.Output)
                {
                    trueOutput = edge.input;
                    trueInput = edge.output;
                }
                else
                {
                    edgesToRemove.Add(edge);
                    continue;
                }
                if (trueOutput != edge.output || trueInput != edge.input)
                {
                    edgesToRemove.Add(edge);
                    if (IsConnectionAllowed(trueOutput, trueInput))
                    {
                        var newEdge = new Edge { output = trueOutput, input = trueInput };
                        var command = new CreateConnectionCommand(this, newEdge);
                        undoManager.ExecuteCommand(command);
                        edgesToAdd.Add(newEdge);
                    }
                }
                else
                {
                    if (!IsConnectionAllowed(trueOutput, trueInput))
                    {
                        edgesToRemove.Add(edge);
                    }
                    else
                    {
                        var command = new CreateConnectionCommand(this, edge);
                        undoManager.ExecuteCommand(command);
                    }
                }
            }
            // Удаляем некорректные соединения
            foreach (var edge in edgesToRemove)
            {
                change.edgesToCreate.Remove(edge);
            }
            // Добавляем исправленные соединения
            if (edgesToAdd.Count > 0)
            {
                if (change.edgesToCreate == null)
                    change.edgesToCreate = new List<Edge>();
                change.edgesToCreate.AddRange(edgesToAdd);
            }
        }
        // Обработка удаленных элементов
        if (change.elementsToRemove != null)
        {
            foreach (var element in change.elementsToRemove.ToList())
            {
                if (element is Edge edge)
                {
                    // Создаем команду для удаления соединения
                    var command = new DeleteEdgeCommand(this, edge);
                    undoManager.ExecuteCommand(command);
                }
                else if (element is BaseNode node)
                {
                    // Защита от удаления EntryNode
                    if (node.EntryPoint)
                    {
                        change.elementsToRemove.Remove(element);
                        EditorUtility.DisplayDialog("Cannot Delete", "The entry point node cannot be deleted.", "OK");
                        continue;
                    }
                    // Создаем команду для удаления узла
                    var command = new DeleteElementCommand(this, node);
                    undoManager.ExecuteCommand(command);
                }
            }
        }
        return change;
    }

    private bool CanEditNodeWithDoubleClick(BaseNode node)
    {
        return node is SpeechNodeText ||
               node is OptionNodeText ||
               node is DebugLogNode ||
               node is DebugWarningNode ||
               node is DebugErrorNode;
    }

    /// <summary>
    /// Проверяет, является ли узел Speech Node
    /// </summary>
    private bool IsSpeechNode(BaseNode node)
    {
        return node is SpeechNode ||
               node is SpeechNodeText ||
               node is SpeechNodeAudio ||
               node is SpeechNodeImage ||
               node is SpeechNodeRandText;
    }

    /// <summary>
    /// Проверяет, является ли узел Option Node
    /// </summary>
    private bool IsOptionNode(BaseNode node)
    {
        return node is OptionNode ||
               node is OptionNodeText ||
               node is OptionNodeAudio ||
               node is OptionNodeImage;
    }

    /// <summary>
    /// Проверяет, является ли узел обычным узлом (не Option)
    /// </summary>
    private bool IsRegularNode(BaseNode node)
    {
        return !IsOptionNode(node);
    }

    private void OnGlobalKeyDown(KeyDownEvent evt)
    {
        // Игнорируем горячие клавиши, когда открыто окно текстового редактора
        if (_activeTextEditorWindow != null)
            return;

        var settings = LoadDialogueSettings();
        bool hotkeysEnabled = settings != null && settings.General.EnableHotkeyUndoRedo;

        if (!hotkeysEnabled)
            return;

        // Ctrl + Z (Windows) или Cmd + Z (Mac) для Undo
        if ((evt.ctrlKey || evt.commandKey) && evt.keyCode == KeyCode.Z && undoManager.CanUndo())
        {
            undoManager.Undo();
            evt.StopPropagation();
        }
    }

    public void DuplicateSelectedNodes()
    {
        var selectedNodes = selection.OfType<BaseNode>()
            .Where(node => !node.EntryPoint)
            .ToList();
        if (selectedNodes.Count == 0)
            return;

        // Получаем позицию для вставки (относительно курсора)
        Vector2 pastePosition = GetMousePositionInGraphSpace();

        // Передаем pastePosition как третий параметр в конструктор
        var command = new DuplicateNodesCommand(this, selectedNodes, pastePosition);
        undoManager.ExecuteCommand(command);
    }

    private Vector2 GetMousePositionInGraphSpace()
    {
        var mousePosition = GUIUtility.GUIToScreenPoint(Event.current.mousePosition);
        var worldMousePosition = contentViewContainer.WorldToLocal(new Vector2(mousePosition.x, mousePosition.y));
        return worldMousePosition;
    }

    public void UpdateGraphBackgroundInternal()
    {
        string[] guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
        DialogueSettingsData settings = null;
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            settings = AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(path);
        }
        if (settings == null)
            return;

        bool useCustom = settings.UI.UseCustomBackgroundColor;
        Color customColor = settings.UI.CustomBackgroundColor;

        // Убираем текущий фон
        if (_gridBackground.parent != null)
            _gridBackground.RemoveFromHierarchy();
        if (_customBackground.parent != null)
            _customBackground.RemoveFromHierarchy();

        // Вставляем нужный
        if (useCustom)
        {
            _customBackground.style.backgroundColor = new StyleColor(customColor);
            Insert(0, _customBackground);
        }
        else
        {
            Insert(0, _gridBackground);
            _gridBackground.StretchToParentSize();
        }
    }

    public static void UpdateGraphBackgroundForAllInstances()
    {
        var graphWindows = Resources.FindObjectsOfTypeAll<DialogueGraph>();
        foreach (var window in graphWindows)
        {
            if (window.graphView != null)
                window.graphView.UpdateGraphBackgroundInternal();
        }
    }

    private void AddSearchWindow()
    {
        searchWindow = ScriptableObject.CreateInstance<NodeSearchWindow>();
        searchWindow.Init(editorWindow, this);
        nodeCreationRequest = context =>
        {
            if (!IsDialogueFileLoaded())
            {
                EditorUtility.DisplayDialog("No File Selected", "Please create or load a dialogue file before adding nodes.", "OK");
                return;
            }
            SearchWindow.Open(new SearchWindowContext(context.screenMousePosition), searchWindow);
        };
    }

    private void OnKeyDown(KeyDownEvent evt)
    {
        if (evt.keyCode == KeyCode.Delete)
        {
            DeleteSelection();
            evt.StopPropagation();
        }
        else if (evt.ctrlKey && evt.keyCode == KeyCode.D)
        {
            DuplicateSelectedNodes();
            evt.StopPropagation();
        }
        else if (evt.ctrlKey && evt.keyCode == KeyCode.C)
        {
            CopySelectedNodes();
            evt.StopPropagation();
        }
        else if (evt.ctrlKey && evt.keyCode == KeyCode.V)
        {
            Vector2 pastePosition = GetMousePositionInGraphSpace();
            PasteNodesAtPosition(pastePosition);
            evt.StopPropagation();
        }
        else if (evt.ctrlKey && evt.keyCode == KeyCode.Comma)
        {
            FocusOnStartNode();
            evt.StopPropagation();
        }
        else if (evt.ctrlKey && evt.shiftKey && evt.keyCode == KeyCode.I)
        {
            var selectedNodes = selection.OfType<BaseNode>().ToList();
            if (selectedNodes.Count == 2)
            {
                var nodeA = selectedNodes[0];
                var nodeB = selectedNodes[1];

                Edge edgeBetween = edges.FirstOrDefault(e =>
                    (e.output.node == nodeA && e.input.node == nodeB) ||
                    (e.output.node == nodeB && e.input.node == nodeA));

                if (edgeBetween != null && !nodeA.EntryPoint && !nodeB.EntryPoint)
                {
                    var midPos = (nodeA.GetPosition().center + nodeB.GetPosition().center) / 2f;
                    var command = new InsertNodeInBetweenCommand(this, edgeBetween, typeof(SpeechNodeText), midPos);
                    undoManager.ExecuteCommand(command);
                    evt.StopPropagation();
                }
            }
        }
        else if (evt.ctrlKey && evt.shiftKey && evt.keyCode == KeyCode.S)
        {
            var selectedNodes = selection.OfType<BaseNode>().ToList();
            if (selectedNodes.Count == 2)
            {
                var nodeA = selectedNodes[0];
                var nodeB = selectedNodes[1];

                Edge edgeBetween = edges.FirstOrDefault(e =>
                    (e.output.node == nodeA && e.input.node == nodeB) ||
                    (e.output.node == nodeB && e.input.node == nodeA));

                if (edgeBetween != null && !nodeA.EntryPoint && !nodeB.EntryPoint)
                {
                    var command = new SwapNodesCommand(this, nodeA, nodeB);
                    undoManager.ExecuteCommand(command);
                    evt.StopPropagation();
                }
            }
        }
    }

    /// <summary>
    /// Мгновенно центрирует камеру на узле EntryNode (Start Node).
    /// Переиспользует существующую логику навигации для сохранения консистентности.
    /// </summary>
    private void FocusOnStartNode()
    {
        var entryNode = nodes.OfType<BaseNode>().FirstOrDefault(n => n.EntryPoint);

        if (entryNode == null)
        {
            Debug.LogWarning("[DialogueGraphView] Start Node (EntryNode) не найден в графе.");
            return;
        }

        ScrollToNode(entryNode.GUID);
    }

    /// <summary>
    /// Определяет поведение WireNode на основе подключенных узлов
    /// </summary>
    private bool IsWireNodeBehavingAsOptionNode(WireNode wireNode)
    {
        // Проверяем исходящие соединения
        foreach (var edge in wireNode.outputContainer[0].Query<Edge>().ToList())
        {
            var targetNode = edge.input?.node as BaseNode;
            if (targetNode != null && IsOptionNode(targetNode))
                return true;
        }

        foreach (var edge in wireNode.inputContainer[0].Query<Edge>().ToList())
        {
            var sourceNode = edge.output?.node as BaseNode;
            if (sourceNode != null && IsOptionNode(sourceNode))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Проверяет, разрешено ли соединение между портами
    /// </summary>
    private bool IsConnectionAllowed(Port startPort, Port targetPort)
    {
        var startNode = startPort.node as BaseNode;
        var targetNode = targetPort.node as BaseNode;
        if (startNode == null || targetNode == null)
            return false;

        if (startPort.direction != Direction.Output || targetPort.direction != Direction.Input)
            return false;

        if (startNode == targetNode)
            return false;

        return true;
    }

    /// <summary>
    /// Определяет совместимые порты для соединения с учётом строгой типизации PreviewDialogueNode.
    /// </summary>
    public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
    {
        var compatiblePorts = new List<Port>();
        var startNode = startPort.node as BaseNode;
        if (startNode == null)
            return compatiblePorts;

        ports.ForEach(port =>
        {
            if (port == null || startPort == null)
                return;

            var targetNode = port.node as BaseNode;
            if (targetNode == null)
                return;

            if (startPort.node == port.node)
                return;

            Port checkOutput;
            Port checkInput;

            if (startPort.direction == Direction.Output)
            {
                checkOutput = startPort;
                checkInput = port;
            }
            else if (startPort.direction == Direction.Input)
            {
                checkOutput = port;
                checkInput = startPort;
            }
            else return;

            if (checkOutput.direction != Direction.Output || checkInput.direction != Direction.Input)
                return;

            if (startNode.EntryPoint && targetNode.EntryPoint)
                return;

            bool isPreviewStart = startNode is PreviewDialogueNode;
            bool isPreviewTarget = targetNode is PreviewDialogueNode;
            if (isPreviewStart || isPreviewTarget)
            {
                Port previewPort = checkInput;
                BaseNode otherNode = isPreviewStart ? targetNode : startNode;

                bool allowed = false;
                if (previewPort.portName == "Background" && otherNode is SetBackgroundNode)
                    allowed = true;
                else if (previewPort.portName == "Sprite" && otherNode is ShowSpriteInSlot)
                    allowed = true;

                if (!allowed)
                    return;
            }

            if (checkInput.direction == Direction.Input && IsOptionNode(targetNode))
            {
                compatiblePorts.Add(port);
                return;
            }

            if (checkInput.direction == Direction.Input &&
                checkInput.capacity == Port.Capacity.Single &&
                checkInput.connections.Count() >= 1)
            {
                if (!IsOptionNode(targetNode))
                    return;
            }

            if (IsConnectionAllowed(checkOutput, checkInput))
                compatiblePorts.Add(port);
        });

        return compatiblePorts;
    }

    /// <summary>
    /// Удаляет соединение и помечает изменения
    /// </summary>
    private void DeleteConnection(Edge edge)
    {
        if (edge == null || edge.parent == null) return;

        var outputNode = edge.output?.node as Node;
        var inputNode = edge.input?.node as Node;

        edge.input?.Disconnect(edge);
        edge.output?.Disconnect(edge);
        RemoveElement(edge);

        outputNode?.RefreshPorts();
        inputNode?.RefreshPorts();

        MarkUnsavedChangeWithoutFile();
    }
    private void GenerateBlackBoard()
    {
        Blackboard = new Blackboard(this);
        Blackboard.title = "Exposed Properties";
        Blackboard.style.minWidth = 300;
        Blackboard.style.maxWidth = 400;
        Blackboard.style.minHeight = 200;
        Blackboard.style.maxHeight = 500;

        var scrollView = new ScrollView();
        scrollView.style.flexGrow = 1;
        scrollView.verticalScrollerVisibility = ScrollerVisibility.Auto;
        scrollView.horizontalScrollerVisibility = ScrollerVisibility.Hidden;

        var intSection = new BlackboardSection { title = "Int Properties (0)" };
        var stringSection = new BlackboardSection { title = "String Properties (0)" };

        scrollView.Add(intSection);
        scrollView.Add(stringSection);
        Blackboard.Add(scrollView);

        IntSection = intSection;
        StringSection = stringSection;

        Blackboard.addItemRequested = blackboard =>
        {
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("Add Int Property"), false, () =>
            {
                var newProperty = new IntExposedProperty();
                IntExposedProperties.Add(newProperty);
                AddIntPropertyToBlackBoard(newProperty);
                UpdateSectionTitles();
            });
            menu.AddItem(new GUIContent("Add String Property"), false, () =>
            {
                var newProperty = new StringExposedProperty();
                StringExposedProperties.Add(newProperty);
                AddStringPropertyToBlackBoard(newProperty);
                UpdateSectionTitles();
            });
            menu.ShowAsContext();
        };

        Blackboard.editTextRequested = (blackboard, element, newValue) =>
        {
            var oldPropertyName = ((BlackboardField)element).text;

            if (IntExposedProperties.Any(x => x.PropertyName == newValue) ||
                StringExposedProperties.Any(x => x.PropertyName == newValue))
            {
                EditorUtility.DisplayDialog("Error", "This property name already exists, please choose another one.", "OK");
                return;
            }

            var intPropertyIndex = IntExposedProperties.FindIndex(x => x.PropertyName == oldPropertyName);
            if (intPropertyIndex >= 0)
            {
                IntExposedProperties[intPropertyIndex].PropertyName = newValue;
                ((BlackboardField)element).text = newValue;
                RefreshAllPropertyNodes();
                return;
            }

            var stringPropertyIndex = StringExposedProperties.FindIndex(x => x.PropertyName == oldPropertyName);
            if (stringPropertyIndex >= 0)
            {
                StringExposedProperties[stringPropertyIndex].PropertyName = newValue;
                ((BlackboardField)element).text = newValue;
                RefreshAllPropertyNodes();
            }
        };

        var closeBtn = new Button(HideBlackboard)
        {
            text = "✕",
            tooltip = "Закрыть Exposed Properties"
        };
        closeBtn.style.position = Position.Absolute;
        closeBtn.style.top = 6;
        closeBtn.style.right = 6;
        closeBtn.style.width = 22;
        closeBtn.style.height = 22;
        closeBtn.style.fontSize = 12;
        closeBtn.style.backgroundColor = new StyleColor(new Color(0.65f, 0.25f, 0.25f));
        closeBtn.style.color = Color.white;
        closeBtn.pickingMode = PickingMode.Position;
        Blackboard.Add(closeBtn);

        var clearButton = new Button(ClearAllProperties)
        {
            text = "Clear All Properties"
        };
        clearButton.style.marginTop = 5;
        clearButton.style.marginLeft = 5;
        clearButton.style.marginRight = 5;
        clearButton.style.marginBottom = 5;
        Blackboard.Add(clearButton);

        Add(Blackboard);

        HideBlackboard();

        UpdateSectionTitles();
    }


    public void AddIntPropertyToBlackBoard(IntExposedProperty intProperty)
    {
        var container = new VisualElement();
        container.style.marginBottom = 5;
        var blackboardField = new BlackboardField
        {
            text = intProperty.PropertyName,
            typeText = "Int"
        };

        var nameField = new TextField("Name:") { value = intProperty.PropertyName };
        var minField = new IntegerField("Min:") { value = intProperty.MinValue };
        var maxField = new IntegerField("Max:") { value = intProperty.MaxValue };
        var valueField = new IntegerField("Value:") { value = intProperty.IntValue };

        nameField.RegisterValueChangedCallback(evt =>
        {
            intProperty.PropertyName = evt.newValue;
            blackboardField.text = evt.newValue;
            UpdateSectionTitles();
            RefreshAllPropertyNodes();
            MarkUnsavedChangeWithoutFile();
        });
        minField.RegisterValueChangedCallback(evt =>
        {
            intProperty.MinValue = evt.newValue;
            if (intProperty.IntValue < evt.newValue)
                valueField.value = evt.newValue;
            MarkUnsavedChangeWithoutFile();
        });
        maxField.RegisterValueChangedCallback(evt =>
        {
            intProperty.MaxValue = evt.newValue;
            if (intProperty.IntValue > evt.newValue)
                valueField.value = evt.newValue;
            MarkUnsavedChangeWithoutFile();
        });
        valueField.RegisterValueChangedCallback(evt =>
        {
            intProperty.IntValue = Mathf.Clamp(evt.newValue, intProperty.MinValue, intProperty.MaxValue);
            valueField.value = intProperty.IntValue;
            MarkUnsavedChangeWithoutFile();
        });

        container.Add(blackboardField);
        container.Add(nameField);
        container.Add(minField);
        container.Add(maxField);
        container.Add(valueField);

        IntSection.Add(container);

        blackboardField.AddManipulator(new ContextualMenuManipulator(evt =>
        {
            evt.menu.AppendAction("Delete", action =>
            {
                int usageCount = 0;
                var conditionNodes = nodes.ToList().OfType<IntConditionNode>();
                var modifyNodes = nodes.ToList().OfType<ModifyIntNode>();
                foreach (var node in conditionNodes)
                    if (node.SelectedProperty == intProperty.PropertyName) usageCount++;
                foreach (var node in modifyNodes)
                    if (node.SelectedProperty == intProperty.PropertyName) usageCount++;

                if (EditorUtility.DisplayDialog("Confirm Delete",
                    $"Property '{intProperty.PropertyName}' is used in {usageCount} nodes.\nDelete anyway?",
                    "Delete", "Cancel"))
                {
                    RemoveIntProperty(intProperty, container);
                }
            });
        }));
    }

    public void AddStringPropertyToBlackBoard(StringExposedProperty stringProperty)
    {
        var container = new VisualElement();
        container.style.marginBottom = 5;
        var blackboardField = new BlackboardField
        {
            text = stringProperty.PropertyName,
            typeText = "String"
        };

        var nameField = new TextField("Name:") { value = stringProperty.PropertyName };
        var valueField = new TextField("Value:") { value = stringProperty.StringValue };

        nameField.RegisterValueChangedCallback(evt =>
        {
            stringProperty.PropertyName = evt.newValue;
            blackboardField.text = evt.newValue;
            UpdateSectionTitles();
            RefreshAllPropertyNodes();
            MarkUnsavedChangeWithoutFile();
        });
        valueField.RegisterValueChangedCallback(evt =>
        {
            stringProperty.StringValue = evt.newValue;
            MarkUnsavedChangeWithoutFile();
        });

        container.Add(blackboardField);
        container.Add(nameField);
        container.Add(valueField);

        StringSection.Add(container);

        blackboardField.AddManipulator(new ContextualMenuManipulator(evt =>
        {
            evt.menu.AppendAction("Delete", action =>
            {
                int usageCount = 0;
                var conditionNodes = nodes.ToList().OfType<StringConditionNode>();
                foreach (var node in conditionNodes)
                    if (node.SelectedProperty == stringProperty.PropertyName) usageCount++;

                if (EditorUtility.DisplayDialog("Confirm Delete",
                    $"Property '{stringProperty.PropertyName}' is used in {usageCount} condition nodes.\nDelete anyway?",
                    "Delete", "Cancel"))
                {
                    RemoveStringProperty(stringProperty, container);
                }
            });
        }));
    }

    private void RemoveIntProperty(IntExposedProperty property, VisualElement container)
    {
        IntExposedProperties.Remove(property);

        var conditionNodes = nodes.ToList().OfType<IntConditionNode>();
        var modifyNodes = nodes.ToList().OfType<ModifyIntNode>();
        foreach (var node in conditionNodes)
        {
            if (node.SelectedProperty == property.PropertyName)
            {
                node.SelectedProperty = "";
                Debug.LogWarning($"Variable {property.PropertyName} was removed but was used in IntConditionNode {node.GUID}");
            }
        }
        foreach (var node in modifyNodes)
        {
            if (node.SelectedProperty == property.PropertyName)
            {
                node.SelectedProperty = "";
                Debug.LogWarning($"Variable {property.PropertyName} was removed but was used in ModifyIntNode {node.GUID}");
            }
        }

        RefreshAllPropertyNodes();
        IntSection.Remove(container);
        UpdateSectionTitles();
        MarkUnsavedChangeWithoutFile();
    }

    private void RemoveStringProperty(StringExposedProperty property, VisualElement container)
    {
        StringExposedProperties.Remove(property);

        var conditionNodes = nodes.ToList().OfType<StringConditionNode>();
        foreach (var node in conditionNodes)
        {
            if (node.SelectedProperty == property.PropertyName)
            {
                node.SelectedProperty = "";
                Debug.LogWarning($"Variable {property.PropertyName} was removed but was used in StringConditionNode {node.GUID}");
            }
        }

        RefreshAllPropertyNodes();
        StringSection.Remove(container);
        UpdateSectionTitles();
        MarkUnsavedChangeWithoutFile();
    }

    private void UpdateSectionTitles()
    {
        if (IntSection != null)
            IntSection.title = $"Int Properties ({IntExposedProperties.Count})";
        if (StringSection != null)
            StringSection.title = $"String Properties ({StringExposedProperties.Count})";
    }

    private void RefreshAllPropertyNodes()
    {
        var allPropertyNodes = nodes.ToList().OfType<IPropertyNode>();

        foreach (var node in allPropertyNodes)
            node.RefreshPropertyDropdown();
    }

    private void ClearAllProperties()
    {
        bool hasProperties = IntExposedProperties.Count > 0 || StringExposedProperties.Count > 0;

        if (!hasProperties)
            return;

        if (!EditorUtility.DisplayDialog("Clear All Properties", "Are you sure you want to remove all exposed properties?", "Yes", "No"))
            return;

        IntExposedProperties.Clear();
        StringExposedProperties.Clear();
        IntSection?.Clear();
        StringSection?.Clear();
        RefreshAllPropertyNodes();
        UpdateSectionTitles();
        Debug.Log("All exposed properties cleared successfully");
        MarkUnsavedChangeWithoutFile();
    }

    public void ClearBlackBoardAndExposedProperties()
        => ClearAllProperties();

    public override EventPropagation DeleteSelection()
    {
        var selectionCopy = selection.ToList();

        foreach (var element in selectionCopy)
        {
            if (element == null) continue;

            switch (element)
            {
                case BaseNode node when node.EntryPoint:
                    EditorUtility.DisplayDialog("Нельзя удалить", "Стартовый узел (EntryNode) не может быть удалён.", "OK");
                    break;

                case BaseNode node:
                    undoManager.ExecuteCommand(new DeleteElementCommand(this, node));
                    break;

                case Edge edge:
                    undoManager.ExecuteCommand(new DeleteEdgeCommand(this, edge));
                    break;

                case DialogueGroup group:
                    undoManager.ExecuteCommand(new DeleteGroupCommand(this, group));
                    break;

                default:
                    break;
            }
        }

        MarkUnsavedChangeWithoutFile();
        return EventPropagation.Stop;
    }

    public void ClearUndoRedoStacks()
        => undoManager.ClearStacks();

    private void OnBaseCharacterChanged()
        => Debug.Log($"Base character changed to: {BaseCharacterGuid}");

    private void ClearGraph()
    {
        var groupsToRemove = this.graphElements.OfType<DialogueGroup>().ToList();

        foreach (var group in groupsToRemove) RemoveElement(group);

        var nodesToRemove = this.nodes.ToList().Where(node => !(node is EntryNode)).ToList();
        foreach (var node in nodesToRemove)
        {
            var edgesToRemove = this.edges
                .Where(e => e.input.node == node || e.output.node == node)
                .ToList();

            foreach (var edge in edgesToRemove)
                RemoveElement(edge);

            RemoveElement(node);
        }
        ClearBlackBoardAndExposedProperties();
        BaseCharacterGuid = string.Empty;
    }

    public void MarkUnsavedChangeWithoutFile()
    {
        var assetField = this.parent?.parent?.Q<ObjectField>("Dialogue File");
        if (assetField?.value == null)
        {
            _hasUnsavedChangesWithoutFile = true;
            if (!_unsavedChangesWarningShown)
            {
                _unsavedChangesWarningShown = true;
                Debug.LogWarning("Диалог не был выбран");
            }
        }
        else
        {
            _hasUnsavedChangesWithoutFile = false;
            _unsavedChangesWarningShown = false;
        }
    }

    public void OpenTextEditor(string initialText, string nodeGuid, Action<string> onTextChanged)
    {
        var settings = LoadDialogueSettings();
        bool isFloatingEnabled = settings != null && settings.UI.EnableFloatingTextEditor;

        if (isFloatingEnabled)
        {
            TextEditorFloatingWindow.Show(this, initialText, nodeGuid, newText =>
            {
                onTextChanged?.Invoke(newText);
                MarkUnsavedChangeWithoutFile();
            });
            return;
        }

        if (_activeTextEditorWindow != null && _activeTextEditorWindow.parent != null)
        {
            _activeTextEditorWindow.RefreshContent(initialText, nodeGuid, onTextChanged);
            return;
        }

        ClearNodeHighlight();
        bool enableBackgroundClose = settings?.UI.CloseTextEditorOnBackgroundClick ?? false;
        var targetNode = nodes.ToList().FirstOrDefault(n => n is BaseNode node && node.GUID == nodeGuid) as VisualElement;

        if (targetNode != null)
        {
            _originalNodeBgColor = targetNode.style.backgroundColor;
            targetNode.style.backgroundColor = new StyleColor(new Color(0.3f, 0.6f, 1f, 0.2f));
            _highlightedNode = targetNode;
        }

        _activeTextEditorWindow = new TextEditorModalWindow(this, initialText, nodeGuid, onTextChanged);
        _activeTextEditorWindow.style.position = Position.Absolute;
        _activeTextEditorWindow.style.top = 30;
        _activeTextEditorWindow.style.right = 0;

        if (enableBackgroundClose)
            CreateEditorClickMask();

        Add(_activeTextEditorWindow);
        ScrollToNode(nodeGuid);
    }

    /// <summary>
    /// Создаёт оверлей-маску для перехвата кликов по фону.
    /// Архитектура: маска вставляется ДО окна редактора, чтобы редактор имел приоритет в hit-testing.
    /// pickingMode = Position гарантирует обработку PointerDownEvent.
    /// </summary>
    internal void CreateEditorClickMask()
    {
        RemoveEditorClickMask();

        _editorClickMask = new VisualElement
        {
            name = "EditorClickMask",
            style = {
                position = Position.Absolute,
                left = 0, right = 0, top = 0, bottom = 0,
                //pickingMode = PickingMode.Position
            }
        };

        _editorClickMask.RegisterCallback<PointerDownEvent>(OnEditorMaskPointerDown, TrickleDown.NoTrickleDown);
        Add(_editorClickMask);
    }


    /// <summary>
    /// Безопасно удаляет маску и отписывается от событий.
    /// Вызывается из TextEditorModalWindow.Close() или при повторном открытии редактора.
    /// </summary>
    internal void RemoveEditorClickMask()
    {
        if (_editorClickMask == null) return;

        _editorClickMask.UnregisterCallback<PointerDownEvent>(OnEditorMaskPointerDown);
        if (_editorClickMask.parent != null)
            Remove(_editorClickMask);

        _editorClickMask = null;
    }

    /// <summary>
    /// Обработчик клика по маске. Останавливает проброс события, чтобы предотвратить панорамирование графа.
    /// </summary>
    private void OnEditorMaskPointerDown(PointerDownEvent evt)
    {
        if (_activeTextEditorWindow == null) return;

        evt.StopPropagation();

        _activeTextEditorWindow.Close();
        RemoveEditorClickMask();
    }

    public void ScrollToNode(string guid)
    {
        var targetNode = nodes.ToList().FirstOrDefault(n => n is BaseNode node && node.GUID == guid);
        if (targetNode == null) return;

        var nodeRect = targetNode.GetPosition();
        var center = nodeRect.center;

        float viewWidth = layout.width > 0 ? layout.width : 800f;
        float viewHeight = layout.height > 0 ? layout.height : 600f;

        Vector3 position = new Vector3(viewWidth * 0.5f - center.x, viewHeight * 0.5f - center.y, 0f);

        UpdateViewTransform(position, contentContainer.resolvedStyle.scale.value);

        MarkDirtyRepaint();
    }

    private void SetViewScroll(Vector2 scrollPosition)
    {
        var viewType = typeof(GraphView);
        var field = viewType.GetField("_viewTransform", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field != null)
        {
            var matrix = Matrix4x4.Translate(new Vector3(-scrollPosition.x, -scrollPosition.y, 0));
            field.SetValue(this, matrix);
        }
    }

    public void ClearNodeSelection()
    {
        foreach (var element in selection.ToList())
        {
            if (element is VisualElement visualElement)
            {
                visualElement.RemoveFromClassList("selected");
            }
        }
        selection.Clear();
    }

    public void ClearNodeHighlight()
    {
        if (_highlightedNode != null && _highlightedNode.parent != null)
            _highlightedNode.style.backgroundColor = _originalNodeBgColor;
        _highlightedNode = null;
    }

    private void OnPortPointerDown(PointerDownEvent evt)
    {
        if (evt.target is Port port && port.direction == Direction.Output)
        {
            _draggedOutputPort = port;
            port.RegisterCallback<PointerUpEvent>(OnPortPointerUp, TrickleDown.TrickleDown);
        }
    }


    private void OnPortPointerUp(PointerUpEvent evt)
    {
        if (_draggedOutputPort == null)
        {
            return;
        }

        Vector2 worldPosition = evt.position;
        Vector2 localPosition = contentViewContainer.WorldToLocal(worldPosition);
        _dragReleasePosition = localPosition;

        _draggedOutputPort.UnregisterCallback<PointerUpEvent>(OnPortPointerUp);

        var settings = LoadDialogueSettings();
        if (settings == null || !settings.General.EnableQuickNodeCreationOnDragDrop)
        {
            _draggedOutputPort = null;
            return;
        }

        // Проверяем, был ли порт отпущен на другом порту
        bool releasedOnPort = false;
        foreach (var element in graphElements)
        {
            if (element is Port port && port.direction == Direction.Input && element.worldBound.Contains(worldPosition))
            {
                releasedOnPort = true;
                break;
            }
        }

        bool releasedOnNode = false;
        foreach (var element in graphElements)
        {
            if (element is Node node && node != _draggedOutputPort.node && element.worldBound.Contains(worldPosition))
            {
                releasedOnNode = true;
                break;
            }
        }

        if (!releasedOnPort && !releasedOnNode)
            ShowFilteredNodeSearchWindow();

        _draggedOutputPort = null;
    }

    private void ShowFilteredNodeSearchWindow()
    {
        if (!IsDialogueFileLoaded())
        {
            EditorUtility.DisplayDialog("No File Selected", "Please create or load a dialogue file before adding nodes.", "OK");
            _draggedOutputPort = null;
            return;
        }

        var draggedOutputPort = _draggedOutputPort;
        if (draggedOutputPort?.node is not BaseNode sourceNode)
        {
            _draggedOutputPort = null;
            return;
        }

        Vector2 screenPosition = _dragReleasePosition;
        if (editorWindow != null && editorWindow.rootVisualElement != null)
        {
            Vector2 worldPosition = contentViewContainer.LocalToWorld(_dragReleasePosition);
            Vector2 rootPosition = editorWindow.rootVisualElement.WorldToLocal(worldPosition);
            Rect windowRect = editorWindow.position;
            screenPosition = new Vector2(
                windowRect.x + rootPosition.x,
                windowRect.y + rootPosition.y
            );
        }

        screenPosition += new Vector2(10, 10);

        var searchWindow = ScriptableObject.CreateInstance<FilteredNodeSearchWindow>();
        searchWindow.Init(editorWindow, this, sourceNode, (nodeType) =>
        {
            if (nodeType != null && draggedOutputPort != null)
            {
                if (draggedOutputPort.capacity == Port.Capacity.Single)
                {
                    foreach (var edge in draggedOutputPort.connections.ToList())
                    {
                        draggedOutputPort.Disconnect(edge);
                        edge.input?.Disconnect(edge);
                        RemoveElement(edge);
                    }
                }

                var command = new CreateNodeAndConnectionCommand(
                    this,
                    nodeType,
                    _dragReleasePosition,
                    draggedOutputPort
                );
                undoManager.ExecuteCommand(command);
            }

            if (_draggedOutputPort == draggedOutputPort)
            {
                _draggedOutputPort = null;
            }
        });

        SearchWindow.Open(new SearchWindowContext(screenPosition), searchWindow);
    }

    private DialogueSettingsData LoadDialogueSettings()
    {
        string[] guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
        if (guids.Length == 0)
            return null;

        string path = AssetDatabase.GUIDToAssetPath(guids[0]);
        return AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(path);
    }

    public void CopySelectedNodes()
    {
        var selectedNodes = selection.OfType<BaseNode>()
            .Where(node => !node.EntryPoint && !(node is WireNode))
            .ToList();

        if (selectedNodes.Count == 0) return;

        var clipboardData = new ClipboardData();

        // Копируем данные узлов
        foreach (var node in selectedNodes)
        {
            clipboardData.nodes.Add(new SerializedNode
            {
                type = node.GetType().FullName,
                guid = node.GUID,
                position = node.GetPosition().position,
                nodeData = node.SerializeNodeData()
            });
        }

        // Копируем связи между узлами
        var edges = this.edges.ToList();
        foreach (var edge in edges)
        {
            if (edge.output?.node is BaseNode outputNode &&
                edge.input?.node is BaseNode inputNode &&
                selectedNodes.Contains(outputNode) &&
                selectedNodes.Contains(inputNode))
            {
                clipboardData.connections.Add(new SerializedConnection
                {
                    sourceGuid = outputNode.GUID,
                    targetGuid = inputNode.GUID,
                    portName = edge.output.portName
                });
            }
        }

        // Вычисляем центр выделения
        Vector2 minPos = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 maxPos = new Vector2(float.MinValue, float.MinValue);
        foreach (var node in selectedNodes)
        {
            var pos = node.GetPosition().position;
            minPos = new Vector2(Mathf.Min(minPos.x, pos.x), Mathf.Min(minPos.y, pos.y));
            maxPos = new Vector2(Mathf.Max(maxPos.x, pos.x), Mathf.Max(maxPos.y, pos.y));
        }

        clipboardData.center = (minPos + maxPos) / 2;
        clipboardData.size = maxPos - minPos;

        // Сохраняем в системный буфер обмена
        string json = JsonUtility.ToJson(clipboardData);
        GUIUtility.systemCopyBuffer = json;

        Debug.Log($"Copied {selectedNodes.Count} nodes to clipboard");
    }

    public void PasteNodesAtPosition(Vector2 position)
    {
        if (string.IsNullOrEmpty(GUIUtility.systemCopyBuffer)) return;

        if (!IsDialogueFileLoaded())
        {
            EditorUtility.DisplayDialog("No File Selected", "Please create or load a dialogue file before pasting nodes.", "OK");
            return;
        }

        var buffer = GUIUtility.systemCopyBuffer.Trim();
        if (!buffer.StartsWith("{"))
        {
            Debug.LogWarning("[GraphView] Буфер обмена не содержит данных узлов (текст проигнорирован).");
            return;
        }

        try
        {
            var clipboardData = JsonUtility.FromJson<ClipboardData>(buffer);
            if (clipboardData == null || clipboardData.nodes == null || clipboardData.nodes.Count == 0)
            {
                Debug.LogWarning("[GraphView] Данные в буфере обмена пусты или имеют неверную структуру.");
                return;
            }

            var command = new PasteNodesCommand(this, clipboardData, position);
            undoManager.ExecuteCommand(command);
        }
        catch (Exception e)
        {
            string snippet = buffer.Length > 50 ? buffer.Substring(0, 50) + "..." : buffer;
            Debug.LogError($"[GraphView] Ошибка парсинга JSON при вставке: {e.Message} Буфер: {snippet}");
        }
    }
    public void CreateNode(Type nodeType, Vector2 position)
    {
        var command = new CreateNodeCommand(this, nodeType, position);
        undoManager.ExecuteCommand(command);
    }

    public void ToggleBlackboard()
    {
        if (_isBlackboardVisible) HideBlackboard();
        else ShowBlackboard();
    }

    /// <summary>
    /// Показывает панель, сохраняя все данные и обработчики.
    /// </summary>
    public void ShowBlackboard()
    {
        if (Blackboard != null)
        {
            Blackboard.style.display = DisplayStyle.Flex;
            _isBlackboardVisible = true;
        }
    }

    /// <summary>
    /// Скрывает панель без удаления из иерархии.
    /// </summary>
    public void HideBlackboard()
    {
        if (Blackboard != null)
        {
            Blackboard.style.display = DisplayStyle.None;
            _isBlackboardVisible = false;
        }
    }

    /// <summary>
    /// Пытается восстановить плавающий редактор текста, если он был открыт до перезапуска Unity.
    /// </summary>
    public void TryRestoreFloatingEditor()
    {
        if (!LoadDialogueSettings()?.UI.EnableFloatingTextEditor ?? false)
            return;

        TextEditorFloatingWindow.TryRestoreSession(this, (guid) =>
        {
            var targetNode = nodes.FirstOrDefault(n => n is BaseNode bn && bn.GUID == guid);
            if (targetNode is SpeechNodeText speechNode) return speechNode.DialogueText;
            if (targetNode is OptionNodeText optionNode) return optionNode.ResponseText;
            if (targetNode is SpeechMessageNode msgNode) return msgNode.DialogueText;
            if (targetNode is SpeechNovellNode novNode) return novNode.DialogueText;
            return "";
        });
    }

    public override void BuildContextualMenu(ContextualMenuPopulateEvent evt)
    {
        base.BuildContextualMenu(evt);
        var selectedGroups = selection.OfType<DialogueGroup>().ToList();
        if (selectedGroups.Count == 1)
        {
            var group = selectedGroups[0];
            var screenPos = GUIUtility.GUIToScreenPoint(evt.localMousePosition);
            evt.menu.AppendAction("Change Group Color", _ => UnityEditor.PopupWindow.Show(new Rect(screenPos, Vector2.one), new GroupColorPickerPopup(group, this)));
        }

        var selectedNodes = selection.OfType<BaseNode>().ToList();
        if (selectedNodes.Count < 2) return;
        bool hasEntryPoint = selectedNodes.Any(n => n.EntryPoint);
        evt.menu.AppendAction("Create Group", (action) =>
        {
            Vector2 center = selectedNodes.Count > 0
                ? selectedNodes.Aggregate(Vector2.zero, (acc, node) => acc + node.GetPosition().center) / selectedNodes.Count
                : contentViewContainer.WorldToLocal(new Vector2(500, 500));
            var command = new CreateGroupCommand(this, "New Group", center - new Vector2(150, 100), selectedNodes);
            undoManager.ExecuteCommand(command);
        });
        if (selectedNodes.Count == 2 && !hasEntryPoint)
        {
            var nodeA = selectedNodes[0];
            var nodeB = selectedNodes[1];
            Edge edgeBetween = edges.FirstOrDefault(e =>
                (e.output.node == nodeA && e.input.node == nodeB) ||
                (e.output.node == nodeB && e.input.node == nodeA));
            if (edgeBetween != null)
            {
                evt.menu.AppendSeparator();
                Vector2 capturedLocalPos = evt.localMousePosition;
                evt.menu.AppendAction("Insert Node Into Incision", (action) =>
                {
                    if (editorWindow == null || undoManager == null) return;
                    Vector2 midPos = (nodeA.GetPosition().center + nodeB.GetPosition().center) / 2f;
                    var searchWindow = ScriptableObject.CreateInstance<NodeSearchWindow>();
                    searchWindow.Init(editorWindow, this);
                    searchWindow.ForcePosition = midPos;
                    searchWindow.OnNodeCreated = (type, pos) =>
                    {
                        var command = new InsertNodeInBetweenCommand(this, edgeBetween, type, pos);
                        undoManager.ExecuteCommand(command);
                    };
                    Vector2 screenPos = GUIUtility.GUIToScreenPoint(capturedLocalPos);
                    SearchWindow.Open(new SearchWindowContext(screenPos), searchWindow);
                });
                evt.menu.AppendAction("Swap places", a =>
                {
                    var command = new SwapNodesCommand(this, nodeA, nodeB);
                    undoManager.ExecuteCommand(command);
                });
            }
        }
    }

    private List<(Type Type, string Name)> GetInsertableNodeTypes()
    {
        var list = new List<(Type, string)>();

        list.Add((typeof(SpeechNodeText), "Speech (Text)"));
        list.Add((typeof(SpeechNodeAudio), "Speech (Audio)"));
        list.Add((typeof(SpeechNodeImage), "Speech (Image)"));
        list.Add((typeof(SpeechNodeRandText), "Speech (Random)"));
        list.Add((typeof(SpeechMessageNode), "Speech Message (Text)"));
        list.Add((typeof(SpeechNovellNode), "Speech Novell (Text)"));

        list.Add((typeof(OptionNodeText), "Option (Text)"));
        list.Add((typeof(OptionNodeAudio), "Option (Audio)"));
        list.Add((typeof(OptionNodeImage), "Option (Image)"));

        list.Add((typeof(PauseNode), "Pause"));
        list.Add((typeof(WireNode), "Wire"));

        list.Add((typeof(ModifyIntNode), "Modify Int"));
        list.Add((typeof(CharacterModifyIntNode), "Modify Character Int"));

        list.Add((typeof(SetBackgroundNode), "Set Background"));
        list.Add((typeof(ClearBackgroundNode), "Clear Background"));

        list.Add((typeof(DebugLogNode), "Debug Log"));
        list.Add((typeof(DebugWarningNode), "Debug Warning"));
        list.Add((typeof(DebugErrorNode), "Debug Error"));

        return list;
    }

    private class GroupColorPickerPopup : PopupWindowContent
    {
        private readonly DialogueGroup _group;
        private readonly DialogueGraphView _graphView;

        public GroupColorPickerPopup(DialogueGroup group, DialogueGraphView graphView)
        {
            _group = group;
            _graphView = graphView;
        }

        public override Vector2 GetWindowSize() => new Vector2(200, 40);

        public override void OnGUI(Rect rect)
        {
            var newColor = EditorGUI.ColorField(rect, string.Empty, _group.BackgroundColor);
            if (newColor != _group.BackgroundColor)
            {
                _group.SetBackgroundColor(newColor);
                _graphView.MarkUnsavedChangeWithoutFile();
            }
        }
    }
}