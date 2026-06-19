#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CustomLogger;
using DialogueSystem.Editor.GitHubBackup;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
#endif

public class DialogueSettingsWindow : EditorWindow
{
    private DialogueSettingsData _settings;
    private VisualElement _root;
    private VisualElement _rightPanel;
    private string[] _categories = { "General", "UI", "File Management", "Audio", "Favorite Nodes", "Statistics", "Testing", "GitHub Backup" };
    private int _selectedCategoryIndex = 0;
    private Dictionary<string, Toggle> _nodeTypeToggles = new Dictionary<string, Toggle>();

    [MenuItem("Dialog System/Settings")]
    public static void ShowWindow()
    {
        var window = GetWindow<DialogueSettingsWindow>("Dialogue Settings");
        window.minSize = new Vector2(600, 400);
    }

    private void OnEnable()
    {
        LoadOrCreateSettings();
        CreateGUI();
    }

    private void LoadOrCreateSettings()
    {
        string[] guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            _settings = AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(path);
        }
        else
        {
            _settings = ScriptableObject.CreateInstance<DialogueSettingsData>();
            if (!AssetDatabase.IsValidFolder("Assets/Tools/RDS/RDS/Settings"))
                AssetDatabase.CreateFolder("Assets/Tools/RDS/RDS", "Settings");
            string path = "Assets/Tools/RDS/RDS/Settings/DialogueSettings.asset";
            AssetDatabase.CreateAsset(_settings, path);
            AssetDatabase.SaveAssets();
        }
    }

    private void CreateGUI()
    {
        _root = rootVisualElement;
        _root.Clear();
        _nodeTypeToggles.Clear();
        var toolbar = new Toolbar();
        var saveButton = new Button(SaveSettings) { text = "Save" };
        toolbar.Add(saveButton);
        _root.Add(toolbar);
        var splitView = new TwoPaneSplitView(0, 200, TwoPaneSplitViewOrientation.Horizontal);
        _root.Add(splitView);
        var leftPanel = new ScrollView();
        for (int i = 0; i < _categories.Length; i++)
        {
            int index = i;
            var button = new Button(() => SelectCategory(index)) { text = _categories[i] };
            if (i == _selectedCategoryIndex) button.AddToClassList("selected");
            leftPanel.Add(button);
        }
        splitView.Add(leftPanel);
        _rightPanel = new VisualElement();
        splitView.Add(_rightPanel);
        RefreshRightPanel();
    }

    private void SelectCategory(int index)
    {
        _selectedCategoryIndex = index;
        CreateGUI();
    }

    private void RefreshRightPanel()
    {
        _rightPanel.Clear();
        switch (_selectedCategoryIndex)
        {
            case 0:
                DrawGeneralSettings();
                break;
            case 1:
                DrawUISettings();
                break;
            case 2:
                DrawFileManagementSettings();
                break;
            case 3:
                DrawAudioSettings();
                break;
            case 4:
                DrawFavoriteNodesSettings();
                break;
            case 5:
                DrawStatisticsSettings();
                break;
            case 6:
                DrawTestingSettings();
                break;
            case 7:
                DrawGitHubBackupSettings();
                break;
        }
    }

    private void DrawGitHubBackupSettings()
    {
        _rightPanel.Add(new Label("GitHub Backup Settings")
        {
            style = { fontSize = 14, unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 10 }
        });

        var enableToggle = new Toggle("Enable GitHub Sync")
        {
            value = _settings.GitHubBackup.EnableGitHubSync,
            tooltip = "Включить автоматическую отправку бэкапов в GitHub."
        };
        enableToggle.RegisterValueChangedCallback(evt =>
        {
            _settings.GitHubBackup.EnableGitHubSync = evt.newValue;
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(enableToggle);

        var repoUrlField = new TextField("Repository URL")
        {
            value = _settings.GitHubBackup.RepositoryUrl,
            tooltip = "URL репозитория (HTTPS). Пример: https://github.com/owner/repo.git"
        };
        repoUrlField.RegisterValueChangedCallback(evt =>
        {
            _settings.GitHubBackup.RepositoryUrl = evt.newValue;
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(repoUrlField);

        var patContainer = new VisualElement { style = { flexDirection = FlexDirection.Row, marginTop = 5, marginBottom = 5, alignItems = Align.Center } };
        var patLabel = new Label("Personal Access Token") { style = { width = 200, marginRight = 5 } };
        var patStatus = new Label(GitHubBackupCredentials.HasPAT() ? "***" : "(not set)")
        {
            style = { flexGrow = 1, color = Color.gray, marginRight = 5 }
        };
        var setPatButton = new Button(() =>
        {
            PATInputDialog.Show(newToken =>
            {
                GitHubBackupCredentials.SetPAT(newToken);
                patStatus.text = GitHubBackupCredentials.HasPAT() ? "***" : "(not set)";
            });
        })
        { text = "Set PAT", style = { width = 100 } };

        patContainer.Add(patLabel);
        patContainer.Add(patStatus);
        patContainer.Add(setPatButton);
        _rightPanel.Add(patContainer);

        var branchField = new TextField("Backup Branch Name")
        {
            value = _settings.GitHubBackup.BackupBranchName,
            tooltip = "Имя ветки для бэкапов. По умолчанию dialogue-backups."
        };
        branchField.RegisterValueChangedCallback(evt =>
        {
            _settings.GitHubBackup.BackupBranchName = evt.newValue;
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(branchField);

        var authorNameField = new TextField("Commit Author Name")
        {
            value = _settings.GitHubBackup.CommitAuthorName,
            tooltip = "Имя автора коммитов."
        };
        authorNameField.RegisterValueChangedCallback(evt =>
        {
            _settings.GitHubBackup.CommitAuthorName = evt.newValue;
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(authorNameField);

        var authorEmailField = new TextField("Commit Author Email")
        {
            value = _settings.GitHubBackup.CommitAuthorEmail,
            tooltip = "Email автора коммитов."
        };
        authorEmailField.RegisterValueChangedCallback(evt =>
        {
            _settings.GitHubBackup.CommitAuthorEmail = evt.newValue;
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(authorEmailField);

        var silentToggle = new Toggle("Silent on Success")
        {
            value = _settings.GitHubBackup.SilentOnSuccess,
            tooltip = "Скрывать успешные пуши из лога (только ошибки)."
        };
        silentToggle.RegisterValueChangedCallback(evt =>
        {
            _settings.GitHubBackup.SilentOnSuccess = evt.newValue;
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(silentToggle);

        var divider = new VisualElement
        {
            style = { height = 1, backgroundColor = new Color(0.3f, 0.3f, 0.3f), marginTop = 15, marginBottom = 10 }
        };
        _rightPanel.Add(divider);

        var buttonRow = new VisualElement { style = { flexDirection = FlexDirection.Row, marginTop = 5 } };

        var testButton = new Button(async () =>
        {
            await TestGitHubConnection(patStatus);
        })
        { text = "Test Connection", style = { flexGrow = 1, marginRight = 5, height = 30 } };

        var pushNowButton = new Button(() =>
        {
            GitHubBackupSyncInitializer.PushNow();
            EditorUtility.DisplayDialog("Push Now",
                "Запущена отправка всех pending/failed бэкапов в GitHub.\n\nСледите за прогрессом в консоли (Custom Logger).",
                "OK");
        })
        { text = "Push Now", style = { flexGrow = 1, height = 30 } };

        buttonRow.Add(testButton);
        buttonRow.Add(pushNowButton);
        _rightPanel.Add(buttonRow);

        _rightPanel.Add(new HelpBox(
            "GitHub Backup синхронизирует все созданные бэкапы в отдельную ветку GitHub.\n\n" +
            "1. Укажите URL репозитория (HTTPS)\n" +
            "2. Создайте Personal Access Token в GitHub (Settings → Developer settings → Personal access tokens → Tokens (classic))\n" +
            "3. Токен должен иметь права: repo (полный доступ)\n" +
            "4. Нажмите 'Test Connection' для проверки\n" +
            "5. Нажмите 'Push Now' для принудительной отправки всех бэкапов\n\n" +
            "Все бэкапы будут отправлены в ветку 'dialogue-backups' отдельными коммитами.\n" +
            "PAT хранится в EditorPrefs и НЕ сохраняется в ScriptableObject.",
            HelpBoxMessageType.Info
        )
        { style = { marginTop = 10 } });
    }

    private async Task TestGitHubConnection(Label patStatus)
    {
        var gitClient = new GitHubBackupGitClient();

        if (string.IsNullOrEmpty(_settings.GitHubBackup.RepositoryUrl))
        {
            EditorUtility.DisplayDialog("Test Connection",
                "❌ Repository URL не задан.\n\nУкажите URL репозитория в поле 'Repository URL'.",
                "OK");
            return;
        }

        if (!GitHubBackupCredentials.HasPAT())
        {
            EditorUtility.DisplayDialog("Test Connection",
                "❌ PAT не задан.\n\nНажмите 'Set PAT' и введите ваш GitHub Personal Access Token.",
                "OK");
            return;
        }

        CUL.Log("[GitHubBackup] Testing connection...");

        var gitAvailable = await gitClient.CheckGitAvailableAsync();
        if (!gitAvailable)
        {
            EditorUtility.DisplayDialog("Test Connection",
                "❌ Git CLI не найден.\n\nУстановите Git и добавьте его в PATH.\nПроверьте: git --version",
                "OK");
            return;
        }

        var remoteAccessible = await gitClient.CheckRemoteAccessibleAsync(
            _settings.GitHubBackup.RepositoryUrl,
            GitHubBackupCredentials.GetPAT()
        );

        if (remoteAccessible)
        {
            EditorUtility.DisplayDialog("Test Connection",
                "✅ Connection successful!\n\n" +
                "Git CLI: OK\n" +
                "Remote: Accessible\n" +
                "PAT: Valid\n\n" +
                "Можете начинать работу — бэкапы будут автоматически отправляться в GitHub.",
                "OK");
        }
        else
        {
            EditorUtility.DisplayDialog("Test Connection",
                "❌ Connection failed.\n\n" +
                "Git CLI: OK\n" +
                "Remote: NOT accessible\n\n" +
                "Проверьте:\n" +
                "1. Правильность Repository URL\n" +
                "2. Действительность PAT (не истёк ли)\n" +
                "3. Права токена (должен быть 'repo')\n" +
                "4. Доступность сети",
                "OK");
        }
    }

    private class PATInputDialog : EditorWindow
    {
        private Action<string> _onSave;
        private TextField _tokenField;

        public static void Show(Action<string> onSave)
        {
            var window = GetWindow<PATInputDialog>(true, "GitHub Personal Access Token");
            window.titleContent = new GUIContent("Set GitHub PAT");
            window.minSize = new Vector2(450, 180);
            window.maxSize = new Vector2(450, 180);
            window._onSave = onSave;
            window.Initialize();
            window.ShowModal();
        }

        private void Initialize()
        {
            var root = rootVisualElement;
            //root.style.padding = 15;

            var helpLabel = new Label(
                "Введите ваш GitHub Personal Access Token.\n\n" +
                "Токен будет сохранён в EditorPrefs и НЕ будет сохранён в ScriptableObject или логах."
            )
            {
                style =
                {
                    fontSize = 11,
                    whiteSpace = WhiteSpace.Normal,
                    marginBottom = 10,
                    color = new Color(0.8f, 0.8f, 0.8f)
                }
            };
            root.Add(helpLabel);

            _tokenField = new TextField("PAT")
            {
                isPasswordField = true,
                maskChar = '●',
                value = GitHubBackupCredentials.GetPAT(),
                tooltip = "Вставьте ваш GitHub Personal Access Token"
            };
            _tokenField.style.marginBottom = 15;
            root.Add(_tokenField);

            var buttonRow = new VisualElement
            {
                style = { flexDirection = FlexDirection.Row, justifyContent = Justify.FlexEnd }
            };

            var clearButton = new Button(() =>
            {
                GitHubBackupCredentials.SetPAT("");
                _onSave?.Invoke("");
                Close();
            })
            { text = "Clear", style = { width = 80, marginRight = 5 } };

            var cancelButton = new Button(() => Close())
            {
                text = "Cancel",
                style = { width = 80, marginRight = 5 }
            };

            var saveButton = new Button(() =>
            {
                var token = _tokenField.value?.Trim();
                if (string.IsNullOrEmpty(token))
                {
                    EditorUtility.DisplayDialog("Invalid Token",
                        "Token cannot be empty.\n\nEnter a valid GitHub Personal Access Token or press 'Clear' to remove it.",
                        "OK");
                    return;
                }
                GitHubBackupCredentials.SetPAT(token);
                _onSave?.Invoke(token);
                Close();
            })
            { text = "Save", style = { width = 80 } };

            buttonRow.Add(clearButton);
            buttonRow.Add(cancelButton);
            buttonRow.Add(saveButton);
            root.Add(buttonRow);

            _tokenField.Focus();
        }
    }

    private void DrawTestingSettings()
    {
        _rightPanel.Add(new Label("Testing Settings")
        {
            style = { fontSize = 14, unityFontStyleAndWeight = FontStyle.Bold }
        });

        var requireButtonPressToggle = new Toggle("Require Button Press (Testing)")
        {
            value = _settings.Testing.RequireButtonPress,
            tooltip = "Глобальное значение Require Button Press для тестирования диалогов в Editor.\n" +
                      "В runtime-сборке значение берётся из JSON-файла настроек игры (DialogueGlobalSettings)."
        };
        requireButtonPressToggle.RegisterValueChangedCallback(evt =>
        {
            _settings.Testing.RequireButtonPress = evt.newValue;
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(requireButtonPressToggle);

        _rightPanel.Add(new HelpBox(
            "Это значение используется только для тестирования в Editor.\n" +
            "В runtime-сборке значение берётся из JSON-файла настроек игры (DialogueGlobalSettings).",
            HelpBoxMessageType.Info
        ));
    }

    private void DrawFavoriteNodesSettings()
    {
        _rightPanel.Add(new Label("Favorite Nodes")
        {
            style =
            {
                fontSize = 14,
                unityFontStyleAndWeight = FontStyle.Bold
            }
        });

        var scrollView = new ScrollView();
        scrollView.style.maxHeight = 400;
        scrollView.style.marginBottom = 10;

        AddNodeCategoryToPanel(scrollView, "Flow Control", new[] {
            "EntryNode", "EndNode", "WireNode", "RandomBranchNode", "PauseNode"
        });

        AddNodeCategoryToPanel(scrollView, "Dialogue Content", new[] {
            "SpeechNodeText", "SpeechNodeImage", "SpeechNodeRandText"
        });

        AddNodeCategoryToPanel(scrollView, "Player Choice", new[] {
            "OptionNodeText", "OptionNodeImage", "TimerNode"
        });

        AddNodeCategoryToPanel(scrollView, "Conditions & Logic", new[] {
            "IntConditionNode", "StringConditionNode"
        });

        AddNodeCategoryToPanel(scrollView, "Variables", new[] {
            "ModifyIntNode"
        });

        AddNodeCategoryToPanel(scrollView, "Characters", new[] {
            "CharacterIntConditionNode", "CharacterModifyIntNode", "CharacterButtonPressNode",
            "CharacterStringConditionNode", "CharacterModifyStringNode", "CharacterFloatConditionNode",
            "CharacterModifyFloatNode", "CharacterBoolConditionNode", "CharacterModifyBoolNode"
        });

        AddNodeCategoryToPanel(scrollView, "UI & Chat Control", new[] {
            "SwitchUIModeNode", "SetBackgroundNode", "ClearBackgroundNode", "PreviewDialogueNode", "SetBgOverlayNode", "PhoneControlNode"
        });

        AddNodeCategoryToPanel(scrollView, "System & Events", new[] {
            "EventNode", "DebugLogNode", "DebugWarningNode", "DebugErrorNode"
        });

        _rightPanel.Add(scrollView);
    }

    private string GetDisplayNameForNodeType(string nodeType)
    {
        Dictionary<string, string> displayNames = new Dictionary<string, string>
        {
            {"SpeechNodeText", "Speech Node"},
            {"SpeechNodeImage", "Speech Image Node"},
            {"SpeechNodeRandText", "Speech Random Node"},
            {"OptionNodeText", "Option Node"},
            {"OptionNodeImage", "Option Image Node"},
            {"IntConditionNode", "Int Condition Node"},
            {"StringConditionNode", "String Condition Node"},
            {"EntryNode", "Entry Node"},
            {"EndNode", "End Node"},
            {"WireNode", "Wire Node"},
            {"RandomBranchNode", "Random Branch Node"},
            {"PauseNode", "Pause Node"},
            {"ModifyIntNode", "Modify Int Node"},
            {"CharacterIntConditionNode", "Character Int Condition Node"},
            {"CharacterModifyIntNode", "Character Modify Int Node"},
            {"CharacterButtonPressNode", "Character Button Press Node"},
            {"SwitchUIModeNode", "Switch UI Mode"},
            {"EventNode", "Event Node"},
            {"DebugLogNode", "Debug Log Node"},
            {"DebugWarningNode", "Debug Warning Node"},
            {"DebugErrorNode", "Debug Error Node"},
            {"TimerNode", "Timer Node"},
            {"CharacterStringConditionNode", "Character String Condition"},
            {"CharacterModifyStringNode", "Character Modify String"},
            {"CharacterFloatConditionNode", "Character Float Condition"},
            {"CharacterModifyFloatNode", "Character Modify Float"},
            {"CharacterBoolConditionNode", "Character Bool Condition"},
            {"CharacterModifyBoolNode", "Character Modify Bool"}
        };
        return displayNames.TryGetValue(nodeType, out string displayName) ? displayName : nodeType;
    }

    private void AddNodeCategoryToPanel(VisualElement parent, string categoryName, string[] nodeTypes)
    {
        var categoryLabel = new Label(categoryName)
        {
            style =
            {
                fontSize = 12,
                unityFontStyleAndWeight = FontStyle.Bold,
                marginTop = 10,
                marginBottom = 5
            }
        };
        parent.Add(categoryLabel);

        foreach (var nodeType in nodeTypes)
        {
            bool isFavorite = _settings.FavoriteNodeTypes.Contains(nodeType);
            var toggle = new Toggle(GetDisplayNameForNodeType(nodeType)) { value = isFavorite };
            toggle.userData = nodeType;
            toggle.RegisterValueChangedCallback(evt =>
            {
                var nodeTypeName = (string)toggle.userData;
                if (evt.newValue)
                {
                    if (!_settings.FavoriteNodeTypes.Contains(nodeTypeName))
                        _settings.FavoriteNodeTypes.Add(nodeTypeName);
                }
                else
                {
                    _settings.FavoriteNodeTypes.Remove(nodeTypeName);
                }
                EditorUtility.SetDirty(_settings);
            });
            _nodeTypeToggles[nodeType] = toggle;
            parent.Add(toggle);
        }
    }

    private void SetAllFavorites(bool isSelected)
    {
        foreach (var toggle in _nodeTypeToggles.Values)
        {
            toggle.SetValueWithoutNotify(isSelected);
        }
        _settings.FavoriteNodeTypes.Clear();
        if (isSelected)
        {
            foreach (var nodeType in _nodeTypeToggles.Keys)
            {
                _settings.FavoriteNodeTypes.Add(nodeType);
            }
        }
        EditorUtility.SetDirty(_settings);
    }

    private void DrawFileManagementSettings()
    {
        _rightPanel.Add(new Label("File Management")
        {
            style =
            {
                fontSize = 14,
                unityFontStyleAndWeight = FontStyle.Bold
            }
        });

        var container = new VisualElement();
        container.style.marginTop = 10;
        container.style.marginBottom = 10;
        container.style.marginLeft = 5;
        container.style.marginRight = 5;

        var enableToggle = new Toggle("Enable Auto-save Location")
        {
            value = _settings.General.enableAutoSaveLocation
        };
        enableToggle.RegisterValueChangedCallback(evt =>
        {
            _settings.General.enableAutoSaveLocation = evt.newValue;
            EditorUtility.SetDirty(_settings);
        });
        container.Add(enableToggle);

        var pathContainer = new VisualElement
        {
            style =
            {
                flexDirection = FlexDirection.Row,
                alignItems = Align.Center,
                marginTop = 5
            }
        };

        string displayPath = !string.IsNullOrEmpty(_settings.General.autoSaveFolderPath)
            ? _settings.General.autoSaveFolderPath
            : "Not set";
        var pathField = new TextField
        {
            value = displayPath,
            isReadOnly = true
        };
        pathField.style.flexGrow = 1;

        var browseButton = new Button(SelectAutoSaveFolder) { text = "📁" };
        browseButton.style.width = 30;
        browseButton.style.marginLeft = 5;
        pathContainer.Add(pathField);
        pathContainer.Add(browseButton);
        container.Add(pathContainer);

        pathContainer.SetEnabled(_settings.General.enableAutoSaveLocation);
        enableToggle.RegisterValueChangedCallback(evt =>
        {
            pathContainer.SetEnabled(evt.newValue);
            EditorUtility.SetDirty(_settings);
        });

        _rightPanel.Add(container);
    }

    private void SelectAutoSaveFolder()
    {
        string initialPath = Application.dataPath;
        if (!string.IsNullOrEmpty(_settings.General.autoSaveFolderPath))
        {
            string fullPath = _settings.GetFullPath();
            if (!string.IsNullOrEmpty(fullPath) && System.IO.Directory.Exists(fullPath))
                initialPath = fullPath;
        }

        string selectedPath = EditorUtility.OpenFolderPanel(
            "Select Auto-save Folder",
            initialPath,
            ""
        );

        if (string.IsNullOrEmpty(selectedPath))
            return;

        if (selectedPath.StartsWith(Application.dataPath))
        {
            _settings.SetAutoSaveFolderPath(selectedPath);
            EditorUtility.SetDirty(_settings);
        }
        else
        {
            EditorUtility.DisplayDialog(
                "Invalid Path",
                "Please select a folder inside the Assets directory.",
                "OK"
            );
            _settings.General.enableAutoSaveLocation = false;
            EditorUtility.SetDirty(_settings);
        }
    }

    private void DrawStatisticsSettings()
    {
        _rightPanel.Add(new Label("Statistics Settings")
        {
            style = { fontSize = 14, unityFontStyleAndWeight = FontStyle.Bold }
        });

        var readingSpeedField = new IntegerField("Reading Speed (words/min)")
        {
            value = _settings.Statistics.ReadingSpeedWordsPerMinute,
            tooltip = "Средняя скорость чтения для расчёта времени прохождения диалога"
        };
        readingSpeedField.RegisterValueChangedCallback(evt =>
        {
            _settings.Statistics.ReadingSpeedWordsPerMinute = Mathf.Clamp(evt.newValue, 50, 500);
            EditorUtility.SetDirty(_settings);
        });

        var descriptionLabel = new Label("Стандартная скорость чтения для русского языка: 200 слов/мин")
        {
            style =
            {
                fontSize = 10,
                color = new StyleColor(Color.gray),
                marginTop = 2,
                marginBottom = 10
            }
        };

        _rightPanel.Add(readingSpeedField);
        _rightPanel.Add(descriptionLabel);
    }

    private void DrawGeneralSettings()
    {
        _rightPanel.Add(new Label("General Settings") { style = { fontSize = 14, unityFontStyleAndWeight = FontStyle.Bold } });

        var delayField = new TextField("Default Message Delay") { value = _settings.General.DefaultMessageDelay };
        delayField.RegisterValueChangedCallback(evt => _settings.General.DefaultMessageDelay = evt.newValue);
        _rightPanel.Add(delayField);

        var autoScrollToggle = new Toggle("Auto Scroll Enabled") { value = _settings.General.AutoScrollEnabled };
        autoScrollToggle.RegisterValueChangedCallback(evt => _settings.General.AutoScrollEnabled = evt.newValue);
        _rightPanel.Add(autoScrollToggle);

        var quickCreateToggle = new Toggle("Enable Quick Node Creation on Drag Drop") { value = _settings.General.EnableQuickNodeCreationOnDragDrop };
        quickCreateToggle.RegisterValueChangedCallback(evt => _settings.General.EnableQuickNodeCreationOnDragDrop = evt.newValue);
        _rightPanel.Add(quickCreateToggle);

        var hotkeyToggle = new Toggle("Enable Undo/Redo Hotkeys (Ctrl+Z/Y)") { value = _settings.General.EnableHotkeyUndoRedo };
        hotkeyToggle.RegisterValueChangedCallback(evt => _settings.General.EnableHotkeyUndoRedo = evt.newValue);
        _rightPanel.Add(hotkeyToggle);

        var autoSaveToggle = new Toggle("Auto-save on Unity close") { value = _settings.General.AutoSaveOnUnityClose };
        autoSaveToggle.RegisterValueChangedCallback(evt => _settings.General.AutoSaveOnUnityClose = evt.newValue);
        _rightPanel.Add(autoSaveToggle);

        var entryNodeMovementToggle = new Toggle("Enable Entry Node Movement")
        {
            value = _settings.General.EnableEntryNodeMovement
        };
        entryNodeMovementToggle.RegisterValueChangedCallback(evt => _settings.General.EnableEntryNodeMovement = evt.newValue);
        _rightPanel.Add(entryNodeMovementToggle);

        var prefixToggle = new Toggle("Enable Log Prefix")
        {
            value = _settings.General.EnableLogPrefix,
            tooltip = "Включить/выключить добавление префикса к логам"
        };

        var prefixField = new TextField("Custom Log Prefix")
        {
            value = _settings.General.CustomLogPrefix,
            tooltip = "Введите текст префикса. Оставляйте пробел в конце, если нужно отделение от текста.",
            isDelayed = true
        };

        prefixToggle.RegisterValueChangedCallback(evt =>
        {
            _settings.General.EnableLogPrefix = evt.newValue;
            EditorUtility.SetDirty(_settings);
            prefixField.SetEnabled(evt.newValue);
        });
        _rightPanel.Add(prefixToggle);

        prefixField.SetEnabled(_settings.General.EnableLogPrefix);
        prefixField.RegisterValueChangedCallback(evt =>
        {
            _settings.General.CustomLogPrefix = evt.newValue ?? "";
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(prefixField);
    }

    private void DrawUISettings()
    {
        _rightPanel.Add(new Label("UI Settings") { style = { fontSize = 14, unityFontStyleAndWeight = FontStyle.Bold } });

        var useCustomBgToggle = new Toggle("Use Custom Background Color") { value = _settings.UI.UseCustomBackgroundColor };
        useCustomBgToggle.RegisterValueChangedCallback(evt => _settings.UI.UseCustomBackgroundColor = evt.newValue);
        _rightPanel.Add(useCustomBgToggle);

        var customBgField = new ColorField("Custom Background Color") { value = _settings.UI.CustomBackgroundColor };
        customBgField.RegisterValueChangedCallback(evt => _settings.UI.CustomBackgroundColor = evt.newValue);
        customBgField.SetEnabled(_settings.UI.UseCustomBackgroundColor);
        useCustomBgToggle.RegisterValueChangedCallback(evt => customBgField.SetEnabled(evt.newValue));
        _rightPanel.Add(customBgField);

        var editorFontSizeField = new IntegerField("Editor Text Font Size")
        {
            value = _settings.UI.EditorTextFontSize,
            tooltip = "Font size for the in-editor text panel only (8-24)."
        };
        editorFontSizeField.RegisterValueChangedCallback(evt =>
        {
            _settings.UI.EditorTextFontSize = Mathf.Clamp(evt.newValue, 8, 24);
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(editorFontSizeField);

        var limitWidthToggle = new Toggle("Limit Speech Node Width")
        {
            value = _settings.UI.LimitSpeechNodeWidth,
            tooltip = "True: Фиксированная ширина (230px). False: Оригинальное поведение без ограничений."
        };
        limitWidthToggle.RegisterValueChangedCallback(evt =>
        {
            _settings.UI.LimitSpeechNodeWidth = evt.newValue;
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(limitWidthToggle);

        var closeEditorToggle = new Toggle("Close Text Editor on Background Click")
        {
            value = _settings.UI.CloseTextEditorOnBackgroundClick,
            tooltip = "Закрывает окно редактирования текста при клике по пустому фону графа"
        };
        closeEditorToggle.RegisterValueChangedCallback(evt =>
        {
            _settings.UI.CloseTextEditorOnBackgroundClick = evt.newValue;
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(closeEditorToggle);

        var floatingEditorToggle = new Toggle("Enable Floating Text Editor")
        {
            value = _settings.UI.EnableFloatingTextEditor,
            tooltip = "Открывает редактор текста в независимом окне EditorWindow вместо встроенной панели."
        };
        floatingEditorToggle.RegisterValueChangedCallback(evt =>
        {
            _settings.UI.EnableFloatingTextEditor = evt.newValue;
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(floatingEditorToggle);

        var zoomDivider = new VisualElement { style = { height = 1, backgroundColor = new Color(0.3f, 0.3f, 0.3f), marginTop = 15, marginBottom = 10 } };
        _rightPanel.Add(zoomDivider);

        var zoomHeader = new Label("Graph View Zoom Limits")
        {
            style = { fontSize = 12, unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 8 }
        };
        _rightPanel.Add(zoomHeader);

        var enableZoomToggle = new Toggle("Enable Zoom")
        {
            value = _settings.UI.EnableZoom,
            tooltip = "Включает или отключает возможность масштабирования графа."
        };
        enableZoomToggle.RegisterValueChangedCallback(evt =>
        {
            _settings.UI.EnableZoom = evt.newValue;
            SafeZoomManipulator.ClearZoomCache();
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(enableZoomToggle);

        var minZoomField = new FloatField("Min Zoom Scale (Отдаление)")
        {
            value = _settings.UI.MinZoomScale,
            tooltip = "Минимальный допустимый масштаб. Не рекомендуется < 0.05f"
        };
        minZoomField.RegisterValueChangedCallback(evt =>
        {
            float clamped = Mathf.Clamp(evt.newValue, 0.01f, _settings.UI.MaxZoomScale - 0.05f);
            _settings.UI.MinZoomScale = clamped;
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(minZoomField);

        var maxZoomField = new FloatField("Max Zoom Scale (Приближение)")
        {
            value = _settings.UI.MaxZoomScale,
            tooltip = "Максимальный допустимый масштаб. Не рекомендуется > 10.0f"
        };
        maxZoomField.RegisterValueChangedCallback(evt =>
        {
            float clamped = Mathf.Clamp(evt.newValue, _settings.UI.MinZoomScale + 0.05f, 20.0f);
            _settings.UI.MaxZoomScale = clamped;
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(maxZoomField);

        var lodDivider = new VisualElement { style = { height = 1, backgroundColor = new Color(0.3f, 0.3f, 0.3f), marginTop = 15, marginBottom = 10 } };
        _rightPanel.Add(lodDivider);

        var lodHeader = new Label("Text Preview LOD (Performance)")
        {
            style = { fontSize = 12, unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 8 }
        };
        _rightPanel.Add(lodHeader);

        var lodToggle = new Toggle("Enable Text LOD (Optimization)")
        {
            value = _settings.UI.EnableTextLOD,
            tooltip = "Скрывает текстовые превью при сильном отдалении графа для оптимизации layout."
        };
        lodToggle.RegisterValueChangedCallback(evt =>
        {
            _settings.UI.EnableTextLOD = evt.newValue;
            EditorUtility.SetDirty(_settings);
            DialogueGraphView.UpdateTextLODSettingsForAllInstances();
        });
        _rightPanel.Add(lodToggle);

        var hideThresholdField = new FloatField("Hide Threshold (Zoom Out)")
        {
            value = _settings.UI.TextLODHideThreshold,
            tooltip = "Текст скрывается при масштабе <= этого значения."
        };
        hideThresholdField.RegisterValueChangedCallback(evt =>
        {
            _settings.UI.TextLODHideThreshold = Mathf.Min(evt.newValue, _settings.UI.TextLODShowThreshold - 0.05f);
            EditorUtility.SetDirty(_settings);
            DialogueGraphView.UpdateTextLODSettingsForAllInstances();
        });
        _rightPanel.Add(hideThresholdField);

        var showThresholdField = new FloatField("Show Threshold (Zoom In)")
        {
            value = _settings.UI.TextLODShowThreshold,
            tooltip = "Текст возвращается при масштабе >= этого значения (гистерезис)."
        };
        showThresholdField.RegisterValueChangedCallback(evt =>
        {
            _settings.UI.TextLODShowThreshold = Mathf.Max(evt.newValue, _settings.UI.TextLODHideThreshold + 0.05f);
            EditorUtility.SetDirty(_settings);
            DialogueGraphView.UpdateTextLODSettingsForAllInstances();
        });
        _rightPanel.Add(showThresholdField);

        var kbNavDivider = new VisualElement
        {
            style = { height = 1, backgroundColor = new Color(0.3f, 0.3f, 0.3f), marginTop = 15, marginBottom = 10 }
        };
        _rightPanel.Add(kbNavDivider);

        var kbNavHeader = new Label("Keyboard Navigation (Graph View)")
        {
            style = { fontSize = 12, unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 8 }
        };
        _rightPanel.Add(kbNavHeader);

        var enableKbNavToggle = new Toggle("Enable Keyboard Navigation")
        {
            value = _settings.UI.EnableKeyboardNavigation,
            tooltip = "Включает быстрое перемещение камеры графа клавишами (← → / , .)."
        };
        enableKbNavToggle.RegisterValueChangedCallback(evt =>
        {
            _settings.UI.EnableKeyboardNavigation = evt.newValue;
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(enableKbNavToggle);

        var panStepField = new FloatField("Pan Step (Base Pixels)")
        {
            value = _settings.UI.KeyboardPanStep,
            tooltip = "Базовый шаг в пикселях при зуме 1.0x. Визуально масштабируется относительно текущего зума."
        };
        panStepField.RegisterValueChangedCallback(evt =>
        {
            _settings.UI.KeyboardPanStep = Mathf.Clamp(evt.newValue, 10f, 200f);
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(panStepField);

        var panIntervalField = new FloatField("Repeat Interval (Seconds)")
        {
            value = _settings.UI.KeyboardPanRepeatInterval,
            tooltip = "Интервал обновления при удержании клавиши. Меньше = плавнее, но выше нагрузка на UI Toolkit."
        };
        panIntervalField.RegisterValueChangedCallback(evt =>
        {
            _settings.UI.KeyboardPanRepeatInterval = Mathf.Clamp(evt.newValue, 0.005f, 0.05f);
            EditorUtility.SetDirty(_settings);
        });
        _rightPanel.Add(panIntervalField);
    }

    private void DrawAudioSettings()
    {
        _rightPanel.Add(new Label("Audio Settings") { style = { fontSize = 14, unityFontStyleAndWeight = FontStyle.Bold } });

        var masterVolumeField = new Slider("Master Volume", 0f, 1f) { value = _settings.General.DefaultMessageDelay != null ? float.Parse(_settings.General.DefaultMessageDelay) : 0.5f };
        masterVolumeField.RegisterValueChangedCallback(evt => _settings.General.DefaultMessageDelay = evt.newValue.ToString());
        _rightPanel.Add(masterVolumeField);

        var muteOnPauseToggle = new Toggle("Mute On Pause") { value = true };
        _rightPanel.Add(muteOnPauseToggle);

        var audioMixerField = new ObjectField("Audio Mixer") { objectType = typeof(UnityEngine.Audio.AudioMixer) };
        _rightPanel.Add(audioMixerField);
    }

    private void SaveSettings()
    {
        EditorUtility.SetDirty(_settings);
        AssetDatabase.SaveAssets();
        DialogueGraphView.UpdateGraphBackgroundForAllInstances();
    }
}