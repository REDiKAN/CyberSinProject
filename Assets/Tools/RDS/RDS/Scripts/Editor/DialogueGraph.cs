using System.Collections;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    /// <summary>
    /// Главное окно редактора диалоговых графов
    /// Содержит тулбар и область для редактирования графа
    /// </summary>
    public class DialogueGraph : EditorWindow
    {
        public DialogueGraphView graphView;
        private string fileName = "New Narrative";
        private bool _isClosingWithUnsavedChanges = false;

        private DialogueStatisticsWindow _statisticsWindow;
        private VisualElement _clickMask;
        private SelectionInfoPanel _selectionPanel;

        /// <summary>
        /// Открывает окно редактора диалоговых графов
        /// </summary>
        [MenuItem("Dialog System/Open Graph Editor")]
        public static void OpenDialogueGraphWindow()
        {
            var window = GetWindow<DialogueGraph>();
            window.titleContent = new GUIContent("Dialogue Graph");
        }

        /// <summary>
        /// Инициализация окна редактора
        /// </summary>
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
                    return changes;
                };

                graphView.UpdateGraphBackgroundInternal();
            }
        }

        private void OnDisable()
        {
            // Предотвращаем рекурсивный вызов при отмене закрытия
            if (_isClosingWithUnsavedChanges)
                return;

            // Проверяем наличие несохраненных изменений
            if (HasUnsavedChanges())
            {
                _isClosingWithUnsavedChanges = true;

                // ДВОЙНАЯ ЗАДЕРЖКА: даёт редактору время завершить переход состояний
                EditorApplication.delayCall += () =>
                {
                    EditorApplication.delayCall += ShowSaveDialogOnClose;
                };

                // БЛОКИРУЕМ немедленную очистку ресурсов — они будут очищены после выбора пользователя
                return;
            }

            // Нормальная очистка при отсутствии изменений
            CleanupResources();
        }

        private void OnKeyDownEvent(KeyDownEvent evt)
        {
            // Проверяем комбинацию Ctrl + S (только Windows)
            if (!evt.ctrlKey || evt.keyCode != KeyCode.S)
                return;

            // Проверяем, что окно редактора активно
            if (EditorWindow.focusedWindow != this)
                return;

            evt.StopPropagation(); // Предотвращаем системное сохранение сцены
            var assetField = rootVisualElement.Q<ObjectField>("Dialogue File");
            var container = assetField?.value as DialogueContainer;

            // Случай: нет привязанного файла
            if (container == null)
            {
                // Проверяем, есть ли хоть какой-то контент помимо EntryNode
                bool hasContent = graphView?.nodes != null &&
                                  graphView.nodes.OfType<BaseNode>().Any(n => !n.EntryPoint);
                if (!hasContent)
                {
                    EditorUtility.DisplayDialog("No File", "No dialogue file is currently loaded. Please create or load one first.", "OK");
                    return;
                }

                DialogueSettingsData settings = LoadDialogueSettings();
                string path = null;

                // Проверяем настройки автосохранения
                if (settings != null && settings.General.enableAutoSaveLocation &&
                    !string.IsNullOrEmpty(settings.General.autoSaveFolderPath) &&
                    settings.IsValidSavePath(settings.General.autoSaveFolderPath))
                {
                    // Используем папку автосохранения
                    string folderPath = settings.GetFullPath();
                    string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    string fileName = $"Dialogue_{timestamp}.asset";
                    path = System.IO.Path.Combine(folderPath, fileName);
                    path = path.Replace("\\", "/");
                }
                else
                {
                    // ВСЕГДА показываем диалог при отключенном автосохранении
                    path = EditorUtility.SaveFilePanelInProject(
                        "Save Dialogue As",
                        "NewDialogue",
                        "asset",
                        "Choose location and name for the dialogue file"
                    );
                    if (string.IsNullOrEmpty(path))
                        return;
                }

                // Запускаем асинхронное создание и сохранение
                AsyncOperationManager.GetInstance(this).StartCoroutine(CreateAndSaveNewDialogueAsync(path));
                return;
            }
            if (container != null)
            {
                SaveCurrentDialogueAsync();
                return;
            }

            // Случай: файл уже задан — просто сохраняем асинхронно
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

            // Управление маской для закрытия по клику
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


        private bool HasUnsavedChanges()
        {
            return graphView?._hasUnsavedChangesWithoutFile == true ||
           (graphView != null && graphView.undoManager != null && graphView.undoManager.CanUndo());
        }

        private void ShowSaveDialogOnClose()
        {
            // Проверка: окно действительно закрывается (не переключение фокуса)
            if (EditorWindow.focusedWindow == this)
            {
                _isClosingWithUnsavedChanges = false;
                return;
            }

            var result = EditorUtility.DisplayDialogComplex(
                "Несохраненные изменения",
                "Диалог содержит несохраненные изменения. Сохранить перед закрытием?",
                "Сохранить",
                "Не сохранять",
                "Отмена"
            );

            switch (result)
            {
                case 0: // Сохранить
                    var container = GetCurrentLoadedContainer();
                    if (container != null)
                    {
                        SaveCurrentDialogueSync(); // Синхронное сохранение
                    }
                    else
                    {
                        CreateNewDialogueSync(); // Синхронное создание + сохранение
                    }
                    CloseWindowGracefully();
                    break;

                case 1: // Не сохранять
                        // Сбрасываем флаги изменений
                    if (graphView != null)
                    {
                        graphView._hasUnsavedChangesWithoutFile = false;
                        graphView._unsavedChangesWarningShown = false;
                    }
                    CloseWindowGracefully();
                    break;

                case 2: // Отмена
                    _isClosingWithUnsavedChanges = false;
                    this.Show();
                    this.Focus();
                    break;
            }
        }

        private void CreateNewDialogueSync()
        {
            DialogueSettingsData settings = LoadDialogueSettings();
            string path = null;

            // Автоматический путь при включённом автосохранении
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
                // Диалог выбора пути (блокирующий)
                path = EditorUtility.SaveFilePanelInProject(
                    "Save New Dialogue",
                    "NewDialogue",
                    "asset",
                    "Choose location for the dialogue file"
                );

                if (string.IsNullOrEmpty(path))
                    return;
            }

            // Создание и сохранение контейнера
            var newContainer = ScriptableObject.CreateInstance<DialogueContainer>();
            var saveUtility = GraphSaveUtility.GetInstance(graphView);
            saveUtility.SaveGraphToExistingContainer(newContainer);

            AssetDatabase.CreateAsset(newContainer, path);
            AssetDatabase.SaveAssets();

            // Обновление UI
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

        /// <summary>
        /// Генерация тулбара с новыми элементами управления
        /// </summary>
        private void GenerateToolbar()
        {
            var toolbar = new Toolbar();

            // Поле выбора существующего файла диалога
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

            // Кнопка создания нового диалога
            toolbar.Add(new Button(CreateNewDialogue) { text = "Create New..." });

            // Кнопка сохранения
            toolbar.Add(new Button(() => SaveCurrentDialogueAsync()) { text = "Save" });

            // Base Character field
            var baseCharacterField = new ObjectField("Base Character")
            {
                objectType = typeof(CharacterData),
                value = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(graphView.BaseCharacterGuid)
            };

            // Кнопка массового заполнения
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

                // === Проверка поля Speaker ===
                if (node is SpeechNode speechNode && speechNode.Speaker == null)
                {
                    speechNode.SetSpeaker(character);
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
                // === Проверка поля CharacterAsset ===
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
                else if (node is CharacterButtonPressNode charButtonPress && charButtonPress.CharacterAsset == null)
                {
                    charButtonPress.CharacterAsset = character;
                    if (charButtonPress.characterField != null)
                        charButtonPress.characterField.SetValueWithoutNotify(character);
                    wasUpdated = true;
                    characterCount++;
                }

                if (wasUpdated)
                    updatedCount++;
            }

            Debug.Log($"[Base Character] Updated {updatedCount} nodes (Speaker: {speakerCount}, Character: {characterCount}) with '{character.name}'");

            if (updatedCount > 0)
                graphView.MarkUnsavedChangeWithoutFile();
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

            // Проверяем настройки автосохранения ПЕРЕД определением пути
            if (settings != null && settings.General.enableAutoSaveLocation &&
                !string.IsNullOrEmpty(settings.General.autoSaveFolderPath) &&
                settings.IsValidSavePath(settings.General.autoSaveFolderPath))
            {
                // Используем папку автосохранения
                string folderPath = settings.GetFullPath();
                string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
                string fileName = $"Dialogue_{timestamp}.asset";
                path = System.IO.Path.Combine(folderPath, fileName);
                path = path.Replace("\\", "/");
            }
            else
            {
                // Показываем диалог выбора папки, если автосохранение отключено
                path = EditorUtility.SaveFilePanelInProject(
                    "Save New Dialogue",
                    "NewDialogue",
                    "asset",
                    "Choose location and name for the dialogue file"
                );
                if (string.IsNullOrEmpty(path))
                    return;
            }

            // Запускаем асинхронное создание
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

            Debug.Log($"[BaseCharacter] Loaded from container: {container.BaseCharacterGuid}");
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


        /// <summary>
        /// Запускает асинхронное сохранение текущего графа
        /// </summary>
        private void SaveCurrentDialogueSync()
        {
            var container = GetCurrentLoadedContainer();
            if (container == null)
                return;

            var saveUtility = GraphSaveUtility.GetInstance(graphView);
            saveUtility.SaveGraphToExistingContainer(container);

            EditorUtility.SetDirty(container);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (graphView != null)
            {
                graphView._hasUnsavedChangesWithoutFile = false;
                graphView._unsavedChangesWarningShown = false;
            }
            Debug.Log("Диалог сохранён перед закрытием");
        }
        /// <summary>
        /// Корутина сохранения с прогресс-баром и очисткой памяти
        /// </summary>
        private IEnumerator SaveDialogueRoutine()
        {
            var progressDialog = ProgressDialog.Show("Saving Dialogue", "Preparing...");
            float progress = 0f;

            // Проверка файла
            var container = GetCurrentLoadedContainer();
            if (container == null)
            {
                progressDialog.Close();
                EditorUtility.DisplayDialog("No File", "No dialogue file is currently loaded...", "OK");
                yield break;
            }

            // Фаза 1: Подготовка данных
            progress = 0.2f;
            progressDialog.UpdateProgress(progress, "Collecting data...");
            yield return null;

            // Фаза 2: Сериализация (Самая тяжелая часть)
            // Для очень больших диалогов здесь можно добавить разбивку на чанки, если GraphSaveUtility поддерживает
            progress = 0.5f;
            progressDialog.UpdateProgress(progress, "Serializing graph (Nodes & Edges)...");
            yield return null;

            var saveUtility = GraphSaveUtility.GetInstance(graphView);
            saveUtility.SaveGraphToExistingContainer(container);

            // Фаза 3: Запись на диск
            progress = 0.8f;
            progressDialog.UpdateProgress(progress, "Writing to disk...");
            yield return null;

            EditorUtility.SetDirty(container);
            AssetDatabase.SaveAssets();

            // === НОВОЕ: Обновляем фон после сохранения настроек ===
            DialogueGraphView.UpdateGraphBackgroundForAllInstances();

            // Фаза 4: Оптимизация памяти (Undo Stack)
            // Решает проблему переполнения памяти из-за неограниченного Undo стека
            progress = 0.9f;
            progressDialog.UpdateProgress(progress, "Optimizing memory...");
            yield return null;

            // Схлопываем undo-операции, чтобы стек не рос бесконечно
            Undo.CollapseUndoOperations(0);

            // Завершение
            progress = 1.0f;
            progressDialog.UpdateProgress(progress, "Finished!");
            yield return null;

            progressDialog.CloseWhenDone();
            EditorUtility.DisplayDialog("Saved", "Dialogue saved successfully!", "OK");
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