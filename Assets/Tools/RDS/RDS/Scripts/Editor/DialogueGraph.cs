using DialogueSystem.Editor.GitHubBackup;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    public class DialogueGraph : EditorWindow
    {
        public DialogueGraphView graphView;
        private string fileName = "New Narrative";
        private bool _isClosingWithUnsavedChanges = false;

        private DialogueStatisticsWindow _statisticsWindow;
        private VisualElement _clickMask;
        private SelectionInfoPanel _selectionPanel;

        [MenuItem("Dialog System/Open Graph Editor")]
        public static void OpenDialogueGraphWindow()
        {
            var window = GetWindow<DialogueGraph>();
            window.titleContent = new GUIContent("Dialogue Graph");
        }

        private void OnEnable()
        {
            ConstructGraphView();
            GenerateToolbar();
            rootVisualElement.RegisterCallback<KeyDownEvent>(OnKeyDownEvent);
            if (graphView != null)
            {
                graphView.graphViewChanged += (changes) =>
                {
                    OnGraphChanged();
                    AutoSaveHandler.NotifyGraphChanged(this);
                    return changes;
                };
                graphView.UpdateGraphBackgroundInternal();
            }
            CharacterChangeNotifier.OnCharacterChanged += OnCharacterChangedHandler;
            CharacterChangeNotifier.OnCharacterDeleted += OnCharacterDeletedHandler;
        }

        private void OnDisable()
        {
            CharacterChangeNotifier.OnCharacterChanged -= OnCharacterChangedHandler;
            CharacterChangeNotifier.OnCharacterDeleted -= OnCharacterDeletedHandler;

            if (_isClosingWithUnsavedChanges)
                return;
            if (AutoSaveHandler.TrySaveOnWindowClose(this))
            {
                CleanupResources();
                return;
            }
            if (HasUnsavedChanges())
            {
                _isClosingWithUnsavedChanges = true;
                EditorApplication.delayCall += () =>
                { EditorApplication.delayCall += ShowSaveDialogOnClose; };
                return;
            }
            CleanupResources();
        }

        private void OnCharacterChangedHandler(CharacterData character)
        {
            if (graphView == null || character == null) return;
            bool affected = false;
            foreach (var node in graphView.nodes)
            {
                if (node is SpeechNode speechNode && speechNode.Speaker == character)
                {
                    speechNode.UpdateValidationState();
                    affected = true;
                }
                else if (node is CharacterIntConditionNode cInt && cInt.CharacterAsset == character)
                {
                    cInt.UpdateUIFromData(); affected = true;
                }
                else if (node is CharacterModifyIntNode cModInt && cModInt.CharacterAsset == character)
                {
                    cModInt.UpdateUIFromData(); affected = true;
                }
                else if (node is CharacterStringConditionNode cStr && cStr.CharacterAsset == character)
                {
                    cStr.UpdateUIFromData(); affected = true;
                }
                else if (node is CharacterModifyStringNode cModStr && cModStr.CharacterAsset == character)
                {
                    cModStr.UpdateUIFromData(); affected = true;
                }
                else if (node is CharacterFloatConditionNode cFlt && cFlt.CharacterAsset == character)
                {
                    cFlt.UpdateUIFromData(); affected = true;
                }
                else if (node is CharacterModifyFloatNode cModFlt && cModFlt.CharacterAsset == character)
                {
                    cModFlt.UpdateUIFromData(); affected = true;
                }
                else if (node is CharacterBoolConditionNode cBool && cBool.CharacterAsset == character)
                {
                    cBool.UpdateUIFromData(); affected = true;
                }
                else if (node is CharacterModifyBoolNode cModBool && cModBool.CharacterAsset == character)
                {
                    cModBool.UpdateUIFromData(); affected = true;
                }
            }
            if (affected) graphView.MarkUnsavedChangeWithoutFile();
        }

        private void OnCharacterDeletedHandler(string characterName)
        {
            Debug.LogWarning($"[DialogueGraph] Character '{characterName}' was deleted. Dialogue reloaded — some nodes may have missing references.");

            var container = GetCurrentLoadedContainer();
            if (container != null) LoadDialogueFromFile(container);
        }


        private void OnKeyDownEvent(KeyDownEvent evt)
        {
            if (!evt.ctrlKey || evt.keyCode != KeyCode.S)
                return;

            if (EditorWindow.focusedWindow != this)
                return;

            evt.StopPropagation();
            var assetField = rootVisualElement.Q<ObjectField>("Dialogue File");
            var container = assetField?.value as DialogueContainer;

            if (container == null)
            {
                bool hasContent = graphView?.nodes != null &&
                                  graphView.nodes.OfType<BaseNode>().Any(n => !n.EntryPoint);
                if (!hasContent)
                {
                    EditorUtility.DisplayDialog("No File", "No dialogue file is currently loaded. Please create or load one first.", "OK");
                    return;
                }

                DialogueSettingsData settings = LoadDialogueSettings();
                string path = null;

                if (settings != null && settings.General.enableAutoSaveLocation &&
                    !string.IsNullOrEmpty(settings.General.autoSaveFolderPath) &&
                    settings.IsValidSavePath(settings.General.autoSaveFolderPath))
                {
                    string folderPath = settings.GetFullPath();
                    string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    string fileName = $"Dialogue_{timestamp}.asset";
                    path = System.IO.Path.Combine(folderPath, fileName);
                    path = path.Replace("\\", "/");
                }
                else
                {
                    path = EditorUtility.SaveFilePanelInProject(
                        "Save Dialogue As",
                        "NewDialogue",
                        "asset",
                        "Choose location and name for the dialogue file"
                    );
                    if (string.IsNullOrEmpty(path))
                        return;
                }

                AsyncOperationManager.GetInstance(this).StartCoroutine(CreateAndSaveNewDialogueAsync(path));
                return;
            }
            if (container != null)
            {
                SaveCurrentDialogueAsync();
                return;
            }

            SaveCurrentDialogueAsync();
        }

        /// <summary>
        /// Обновляет позицию и состояние панели выделения каждый кадр редактора.
        /// </summary>
        private void UpdateSelectionPanel()
        {
            if (_selectionPanel == null || graphView == null) return;

            if (graphView._activeTextEditorWindow != null) return;

            var selectedNodes = graphView.selection.OfType<BaseNode>().ToList();
            int count = selectedNodes.Count;
            if (count == 0)
            {
                _selectionPanel.UpdateState(default, 1f, 0);
                return;
            }
            Rect bounds = selectedNodes[0].GetPosition();
            foreach (var node in selectedNodes)
            {
                Rect nodePos = node.GetPosition();
                float xMin = Mathf.Min(bounds.xMin, nodePos.xMin);
                float yMin = Mathf.Min(bounds.yMin, nodePos.yMin);
                float xMax = Mathf.Max(bounds.xMax, nodePos.xMax);
                float yMax = Mathf.Max(bounds.yMax, nodePos.yMax);
                bounds = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
            }
            float scale = graphView.scale;
            _selectionPanel.UpdateState(bounds, scale, count);
        }

        private void ToggleStatisticsWindow()
        {
            if (_statisticsWindow == null)
            {
                _statisticsWindow = new DialogueStatisticsWindow(graphView);
                graphView.Add(_statisticsWindow);
            }

            _statisticsWindow.ToggleVisibility();

            if (_statisticsWindow.IsVisible())
                CreateClickMask();
            else
                RemoveClickMask();
        }

        private void CreateClickMask()
        {
            if (_clickMask != null) return;

            _clickMask = new VisualElement();

            _clickMask.style.position = Position.Absolute;
            _clickMask.pickingMode = PickingMode.Position;

            _clickMask.style.width = Length.Percent(100);
            _clickMask.style.height = Length.Percent(100);

            _clickMask.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (_statisticsWindow != null && _statisticsWindow.IsVisible())
                {
                    var localPoint = _statisticsWindow.WorldToLocal(evt.position);
                    if (!ContainsPoint(_statisticsWindow, localPoint))
                    {
                        _statisticsWindow.Close();
                        RemoveClickMask();
                    }
                }
            });

            graphView.Add(_clickMask);
        }

        private void RemoveClickMask()
        {
            if (_clickMask != null && _clickMask.parent != null)
            {
                graphView.Remove(_clickMask);
                _clickMask = null;
            }
        }

        private void OnGraphChanged()
        {
            if (_statisticsWindow != null && _statisticsWindow.IsVisible())
            {
                _statisticsWindow.UpdateStatistics();
            }
        }

        private bool ContainsPoint(VisualElement element, Vector2 point)
        {
            return point.x >= 0 && point.x <= element.layout.width &&
                   point.y >= 0 && point.y <= element.layout.height;
        }


        public bool HasUnsavedChanges()
        {
            return graphView?._hasUnsavedChangesWithoutFile == true || 
                (graphView != null && graphView.undoManager != null && graphView.undoManager.CanUndo());
        }

        private void ShowSaveDialogOnClose()
        {
            if (EditorWindow.focusedWindow == this)
            {
                _isClosingWithUnsavedChanges = false;
                return;
            }

            bool shouldSave = EditorUtility.DisplayDialog(
                "Несохраненные изменения",
                "Диалог содержит несохраненные изменения. Сохранить перед закрытием?",
                "Сохранить",
                "Не сохранять"
            );

            if (shouldSave)
            {
                var container = GetCurrentLoadedContainer();
                if (container != null)
                {
                    SaveCurrentDialogueSync();
                }
                else
                {
                    CreateNewDialogueSync();
                }
            }
            else
            {
                // Пользователь выбрал "Не сохранять" или закрыл диалог крестиком.
                // В обоих случаях мы НЕ сохраняем и закрываем окно.
                if (graphView != null)
                {
                    graphView._hasUnsavedChangesWithoutFile = false;
                    graphView._unsavedChangesWarningShown = false;
                }
            }

            // Гарантированное завершение сессии после выбора пользователя.
            // Кнопки "Отмена" (возврата к редактированию) здесь нет.
            CloseWindowGracefully();
        }

        private void CreateNewDialogueSync()
        {
            DialogueSettingsData settings = LoadDialogueSettings();
            string path = null;

            if (settings != null && settings.General.enableAutoSaveLocation &&
                !string.IsNullOrEmpty(settings.General.autoSaveFolderPath) &&
                settings.IsValidSavePath(settings.General.autoSaveFolderPath))
            {
                string folderPath = settings.GetFullPath();
                string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string fileName = $"Dialogue_{timestamp}.asset";
                path = System.IO.Path.Combine(folderPath, fileName).Replace("\\", "/");
            }
            else
            {
                path = EditorUtility.SaveFilePanelInProject(
                    "Save New Dialogue",
                    "NewDialogue",
                    "asset",
                    "Choose location for the dialogue file"
                );

                if (string.IsNullOrEmpty(path))
                    return;
            }

            var newContainer = ScriptableObject.CreateInstance<DialogueContainer>();
            var saveUtility = GraphSaveUtility.GetInstance(graphView);
            saveUtility.SaveGraphToExistingContainer(newContainer);

            AssetDatabase.CreateAsset(newContainer, path);
            AssetDatabase.SaveAssets();

            var assetField = rootVisualElement.Q<ObjectField>("Dialogue File");
            if (assetField != null)
                assetField.SetValueWithoutNotify(newContainer);

            LoadDialogueFromFile(newContainer);

            if (graphView != null)
            {
                graphView._hasUnsavedChangesWithoutFile = false;
                graphView._unsavedChangesWarningShown = false;
            }

            Debug.Log($"Создан и сохранён новый диалог: {path}");
        }

        private void CloseWindowGracefully()
        {
            CleanupResources();
            this.Close();
        }

        private void CleanupResources()
        {
            EditorApplication.update -= UpdateSelectionPanel;

            rootVisualElement.UnregisterCallback<KeyDownEvent>(OnKeyDownEvent);
            if (graphView != null)
                rootVisualElement.Remove(graphView);
        }


        /// <summary>
        /// Создает область для редактирования графа
        /// </summary>
        private void ConstructGraphView()
        {
            graphView = new DialogueGraphView(this)
            {
                name = "Dialogue Graph"
            };
            graphView.StretchToParentSize();
            rootVisualElement.Add(graphView);

            _selectionPanel = new SelectionInfoPanel();
            graphView.contentViewContainer.Add(_selectionPanel);

            EditorApplication.update += UpdateSelectionPanel;
        }

        private void GenerateToolbar()
        {
            var toolbar = new Toolbar();

            var dialogueAssetField = new ObjectField("Dialogue File")
            {
                objectType = typeof(DialogueContainer),
                value = null
            };
            dialogueAssetField.name = "Dialogue File";
            dialogueAssetField.RegisterValueChangedCallback(evt =>
            {
                if (evt.newValue is DialogueContainer container)
                {
                    LoadDialogueFromFile(container);
                }
            });
            toolbar.Add(dialogueAssetField);

            toolbar.Add(new Button(CreateNewDialogue) { text = "Create New..." });

            toolbar.Add(new Button(() => SaveCurrentDialogueSync()) { text = "Save" });

            var baseCharacterField = new ObjectField("Base Character")
            {
                objectType = typeof(CharacterData),
                value = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(graphView.BaseCharacterGuid)
            };

            var applyButton = new Button(() => FillEmptyCharacterFields(baseCharacterField))
            {
                text = "⬇ Apply",
                tooltip = "Применить Base Character ко всем пустым полям Speaker/Character",
                enabledSelf = false
            };
            applyButton.name = "BaseCharacterApplyButton";

            baseCharacterField.RegisterValueChangedCallback(evt =>
            {
                var character = evt.newValue as CharacterData;

                string newGuid = AssetDatabaseHelper.GetAssetGuid(character);
                if (graphView.BaseCharacterGuid != newGuid)
                {
                    graphView.BaseCharacterGuid = newGuid;
                    Debug.Log($"[BaseCharacter] Toolbar updated GUID to: {newGuid}");
                }

                graphView.MarkUnsavedChangeWithoutFile();

                if (applyButton != null)
                    applyButton.SetEnabled(character != null);
            });
            toolbar.Add(baseCharacterField);
            toolbar.Add(applyButton);

            var propsButton = new Button(() => graphView.ToggleBlackboard())
            {
                text = "📋 Props",
                tooltip = "Показать/скрыть Exposed Properties",
                style = { marginLeft = 10 }
            };
            toolbar.Add(propsButton);

            rootVisualElement.Add(toolbar);


            var statsButton = new Button(ToggleStatisticsWindow)
            {
                text = "📊 Stats",
                style = { marginLeft = 10 }
            };
            toolbar.Add(statsButton);

            var alignButton = new Button(() => ShowAlignSettingsWindow())
            {
                text = "📐 Align",
                tooltip = "Автоматически выровнять все узлы графа для удобного просмотра",
                style = { marginLeft = 10 }
            };
            toolbar.Add(alignButton);

            rootVisualElement.Add(toolbar);
        }


        /// <summary>
        /// Заполняет поля Speaker/Character только в пустых узлах
        /// </summary>
        private void FillEmptyCharacterFields(ObjectField baseCharacterField)
        {
            var character = baseCharacterField.value as CharacterData;
            if (character == null)
            {
                Debug.LogWarning("[Base Character] No character selected");
                return;
            }

            int updatedCount = 0;
            int speakerCount = 0;
            int characterCount = 0;

            foreach (var node in graphView.nodes)
            {
                bool wasUpdated = false;

                if (node is SpeechNovellNode novNode && novNode.Speaker == null)
                {
                    novNode.SetSpeaker(character);
                    novNode.ApplyCharacterSettings(character);
                    wasUpdated = true;
                    speakerCount++;
                }
                else if (node is SpeechMessageNode msgNode && msgNode.Speaker == null)
                {
                    msgNode.SetSpeaker(character);
                    wasUpdated = true;
                    speakerCount++;
                }
                else if (node is SpeechNodeText speechTextNode && speechTextNode.Speaker == null)
                {
                    speechTextNode.SetSpeaker(character);
                    wasUpdated = true;
                    speakerCount++;
                }
                else if (node is SpeechNodeImage speechImageNode && speechImageNode.Speaker == null)
                {
                    speechImageNode.SetSpeaker(character);
                    wasUpdated = true;
                    speakerCount++;
                }
                else if (node is SpeechNodeRandText speechRandNode && speechRandNode.Speaker == null)
                {
                    speechRandNode.SetSpeaker(character);
                    wasUpdated = true;
                    speakerCount++;
                }
                else if (node is SpeechNodeAudio speechAudioNode && speechAudioNode.Speaker == null)
                {
                    speechAudioNode.SetSpeaker(character);
                    wasUpdated = true;
                    speakerCount++;
                }
                else if (node is SpeechNode speechNode && speechNode.Speaker == null)
                {
                    speechNode.SetSpeaker(character);
                    wasUpdated = true;
                    speakerCount++;
                }
                else if (node is CharacterIntConditionNode charIntCond && charIntCond.CharacterAsset == null)
                {
                    charIntCond.CharacterAsset = character;
                    charIntCond.UpdateUIFromData();
                    wasUpdated = true;
                    characterCount++;
                }
                else if (node is CharacterModifyIntNode charModifyInt && charModifyInt.CharacterAsset == null)
                {
                    charModifyInt.CharacterAsset = character;
                    charModifyInt.UpdateUIFromData();
                    wasUpdated = true;
                    characterCount++;
                }
                else if (node is CharacterStringConditionNode charStringCond && charStringCond.CharacterAsset == null)
                {
                    charStringCond.CharacterAsset = character;
                    charStringCond.UpdateUIFromData();
                    wasUpdated = true;
                    characterCount++;
                }
                else if (node is CharacterModifyStringNode charModifyString && charModifyString.CharacterAsset == null)
                {
                    charModifyString.CharacterAsset = character;
                    charModifyString.UpdateUIFromData();
                    wasUpdated = true;
                    characterCount++;
                }
                else if (node is CharacterFloatConditionNode charFloatCond && charFloatCond.CharacterAsset == null)
                {
                    charFloatCond.CharacterAsset = character;
                    charFloatCond.UpdateUIFromData();
                    wasUpdated = true;
                    characterCount++;
                }
                else if (node is CharacterModifyFloatNode charModifyFloat && charModifyFloat.CharacterAsset == null)
                {
                    charModifyFloat.CharacterAsset = character;
                    charModifyFloat.UpdateUIFromData();
                    wasUpdated = true;
                    characterCount++;
                }
                else if (node is CharacterBoolConditionNode charBoolCond && charBoolCond.CharacterAsset == null)
                {
                    charBoolCond.CharacterAsset = character;
                    charBoolCond.UpdateUIFromData();
                    wasUpdated = true;
                    characterCount++;
                }
                else if (node is CharacterModifyBoolNode charModifyBool && charModifyBool.CharacterAsset == null)
                {
                    charModifyBool.CharacterAsset = character;
                    charModifyBool.UpdateUIFromData();
                    wasUpdated = true;
                    characterCount++;
                }

                if (wasUpdated) updatedCount++;
            }

            Debug.Log($"[Base Character] Updated {updatedCount} nodes (Speaker: {speakerCount}, Character: {characterCount}) with '{character.name}'");
            if (updatedCount > 0) graphView.MarkUnsavedChangeWithoutFile();
        }

        /// <summary>
        /// Показывает окно настроек выравнивания
        /// </summary>
        private void ShowAlignSettingsWindow()
        {
            AlignSettingsWindow.ShowWindow((settings) =>
            {
                if (graphView != null)
                {
                    graphView.Align(settings);
                }
            });
        }

        /// <summary>
        /// Создаёт новый диалог и сохраняет его по пути в зависимости от настроек автосохранения
        /// </summary>
        private void CreateNewDialogue()
        {
            DialogueSettingsData settings = LoadDialogueSettings();
            string path = null;

            if (settings != null && settings.General.enableAutoSaveLocation &&
                !string.IsNullOrEmpty(settings.General.autoSaveFolderPath) &&
                settings.IsValidSavePath(settings.General.autoSaveFolderPath))
            {
                string folderPath = settings.GetFullPath();
                string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string fileName = $"Dialogue_{timestamp}.asset";
                path = System.IO.Path.Combine(folderPath, fileName);
                path = path.Replace("\\", "/");
            }
            else
            {
                path = EditorUtility.SaveFilePanelInProject(
                    "Save New Dialogue",
                    "NewDialogue",
                    "asset",
                    "Choose location and name for the dialogue file"
                );
                if (string.IsNullOrEmpty(path))
                    return;
            }

            AsyncOperationManager.GetInstance(this).StartCoroutine(CreateAndSaveNewDialogueAsync(path));
        }

        /// <summary>
        /// Асинхронная операция создания и сохранения нового диалога
        /// </summary>
        private IEnumerator CreateAndSaveNewDialogueAsync(string path)
        {
            var progressDialog = ProgressDialog.Show("Creating New Dialogue", "Initializing...");
            float progress = 0f;

            // Шаг 1: Подготовка контейнера
            progress = 0.2f;
            progressDialog.UpdateProgress(progress, "Creating container...");
            yield return null;

            var newContainer = ScriptableObject.CreateInstance<DialogueContainer>();
            var saveUtility = GraphSaveUtility.GetInstance(graphView);

            // Шаг 2: Сериализация (Фрагментация операции)
            progress = 0.5f;
            progressDialog.UpdateProgress(progress, "Serializing graph data...");
            yield return null;

            saveUtility.SaveGraphToExistingContainer(newContainer);

            // Шаг 3: Запись на диск
            progress = 0.8f;
            progressDialog.UpdateProgress(progress, "Saving asset file...");
            yield return null;

            AssetDatabase.CreateAsset(newContainer, path);
            AssetDatabase.SaveAssets();

            // Шаг 4: Финализация
            progress = 1.0f;
            progressDialog.UpdateProgress(progress, "Done!");
            yield return null;

            progressDialog.CloseWhenDone();

            // Обновляем UI
            var assetField = rootVisualElement.Q<ObjectField>("Dialogue File");
            if (assetField != null)
                assetField.SetValueWithoutNotify(newContainer);

            LoadDialogueFromFile(newContainer);

            graphView._hasUnsavedChangesWithoutFile = false;
            graphView._unsavedChangesWarningShown = false;

            Debug.Log($"Создан новый диалог: {path}");
            EditorUtility.DisplayDialog("Success", $"Диалог создан и открыт: {fileName}", "OK");
        }

        private DialogueSettingsData LoadDialogueSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(path);
            }
            return null;
        }

        /// <summary>
        /// Загружает диалог из выбранного в ObjectField контейнера
        /// </summary>
        private void LoadDialogueFromFile(DialogueContainer container)
        {
            if (container == null) return;

            string assetPath = AssetDatabase.GetAssetPath(container);
            string fileName = System.IO.Path.GetFileNameWithoutExtension(assetPath);

            if (!string.IsNullOrEmpty(fileName) && container.name != fileName)
            {
                container.name = fileName;
                EditorUtility.SetDirty(container);
                AssetDatabase.SaveAssetIfDirty(container);
            }

            titleContent = new GUIContent($"Dialogue Graph: {fileName}");

            var assetField = rootVisualElement.Q<ObjectField>("Dialogue File");
            if (assetField != null)
            {
                assetField.SetValueWithoutNotify(container);
            }

            graphView.BaseCharacterGuid = container.BaseCharacterGuid;
            var baseCharField = rootVisualElement.Q<ObjectField>("Base Character");
            if (baseCharField != null)
            {
                var charData = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(container.BaseCharacterGuid);
                baseCharField.SetValueWithoutNotify(charData);
            }

            var saveUtility = GraphSaveUtility.GetInstance(graphView);
            saveUtility.LoadGraphFromContainer(container);
            graphView.TryRestoreFloatingEditor();

            graphView.Focus();
        }

        /// <summary>
        /// Открывает проводник для выбора существующего .asset файла диалога
        /// </summary>
        private void LoadDialogueFromFileBrowser()
        {
            string path = EditorUtility.OpenFilePanel(
                "Load Dialogue File",
                Application.dataPath,
                "asset"
            );
            if (string.IsNullOrEmpty(path)) return;

            // Преобразуем абсолютный путь в относительный от Assets
            if (!path.StartsWith(Application.dataPath))
            {
                EditorUtility.DisplayDialog("Invalid Path", "Please select a file inside the Assets folder.", "OK");
                return;
            }
            string relativePath = "Assets" + path.Substring(Application.dataPath.Length);
            var container = AssetDatabase.LoadAssetAtPath<DialogueContainer>(relativePath);
            if (container == null)
            {
                EditorUtility.DisplayDialog("Invalid File", "Selected file is not a valid DialogueContainer.", "OK");
                return;
            }

            // Обновляем ObjectField
            var assetField = rootVisualElement.Q<ObjectField>("Dialogue File");
            if (assetField != null)
                assetField.SetValueWithoutNotify(container);

            LoadDialogueFromFile(container);
            graphView._hasUnsavedChangesWithoutFile = false;
            graphView._unsavedChangesWarningShown = false;
        }
        public void SaveCurrentDialogueAsync()
        {
            AsyncOperationManager.GetInstance(this).StartCoroutine(SaveDialogueRoutine());
        }

        public void SaveCurrentDialogueSync()
        {
            var container = GetCurrentLoadedContainer();
            if (container == null)
            {
                EditorUtility.DisplayDialog("No File", "No dialogue file is currently loaded.", "OK");
                return;
            }
            string targetPath = AssetDatabase.GetAssetPath(container);
            if (!string.IsNullOrEmpty(targetPath) && File.Exists(targetPath))
            {
                var settings = LoadDialogueSettings();
                int maxCount = settings?.General.AutoSaveMaxBackupCount ?? 10;
                string backupPath = AutoSaveHandler.CreateVersionedBackup(targetPath, maxCount);
                if (!string.IsNullOrEmpty(backupPath) && settings != null && settings.GitHubBackup.EnableGitHubSync)
                    GitHubBackupSyncInitializer.EnqueueBackup(backupPath);
            }
            AssetDatabase.StartAssetEditing();
            try
            {
                var saveUtility = GraphSaveUtility.GetInstance(graphView);
                saveUtility.SaveGraphToExistingContainer(container);
                EditorUtility.SetDirty(container);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            if (graphView != null)
            {
                graphView._hasUnsavedChangesWithoutFile = false;
                graphView._unsavedChangesWarningShown = false;
            }
        }

        private IEnumerator SaveDialogueRoutine()
        {
            var progressDialog = ProgressDialog.Show("Saving Dialogue", "Preparing...");
            float progress = 0f;

            var container = GetCurrentLoadedContainer();
            if (container == null)
            {
                progressDialog.Close();
                EditorUtility.DisplayDialog("No File", "No dialogue file is currently loaded...", "OK");
                yield break;
            }

            string targetPath = AssetDatabase.GetAssetPath(container);
            if (!string.IsNullOrEmpty(targetPath) && System.IO.File.Exists(targetPath))
            {
                var settings = LoadDialogueSettings();
                int maxCount = settings?.General.AutoSaveMaxBackupCount ?? 10;
                string backupPath = AutoSaveHandler.CreateVersionedBackup(targetPath, maxCount);

                if (!string.IsNullOrEmpty(backupPath) && settings != null && settings.GitHubBackup.EnableGitHubSync)
                    GitHubBackupSyncInitializer.EnqueueBackup(backupPath);
            }

            progress = 0.2f;
            progressDialog.UpdateProgress(progress, "Collecting data...");
            yield return null;

            progress = 0.5f;
            progressDialog.UpdateProgress(progress, "Serializing graph (Nodes & Edges)...");
            yield return null;
            var saveUtility = GraphSaveUtility.GetInstance(graphView);
            saveUtility.SaveGraphToExistingContainer(container);

            progress = 0.8f;
            progressDialog.UpdateProgress(progress, "Writing to disk...");
            yield return null;
            EditorUtility.SetDirty(container);
            AssetDatabase.SaveAssets();
            DialogueGraphView.UpdateGraphBackgroundForAllInstances();

            progress = 0.9f;
            progressDialog.UpdateProgress(progress, "Optimizing memory...");
            yield return null;
            Undo.CollapseUndoOperations(0);

            progress = 1.0f;
            progressDialog.UpdateProgress(progress, "Finished!");
            yield return null;
            progressDialog.CloseWhenDone();

            if (graphView != null)
            {
                graphView._hasUnsavedChangesWithoutFile = false;
                graphView._unsavedChangesWarningShown = false;
            }

            Debug.Log("Диалог сохранён вручную");
        }

        /// <summary>
        /// Вспомогательный метод: получает текущий загруженный контейнер по пути
        /// </summary>
        public DialogueContainer GetCurrentLoadedContainer()
        {
            var assetField = rootVisualElement.Q<ObjectField>("Dialogue File");
            return assetField?.value as DialogueContainer;
        }

        private void UpdateAllSpeechNodesSpeaker(CharacterData character)
        {
            if (character == null) return;

            foreach (var node in graphView.nodes)
            {
                if (node is SpeechNode speechNode && speechNode.Speaker == null)
                    speechNode.SetSpeaker(character);
                else if (node is SpeechNodeImage speechImageNode && speechImageNode.Speaker == null)
                    speechImageNode.SetSpeaker(character);
                else if (node is SpeechNodeRandText speechRandNode && speechRandNode.Speaker == null)
                    speechRandNode.SetSpeaker(character);
            }
        }
    }
}