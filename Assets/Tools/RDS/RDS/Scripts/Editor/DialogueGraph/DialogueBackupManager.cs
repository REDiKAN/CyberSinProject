#if UNITY_EDITOR
using CustomLogger;
using DialogueSystem.Editor.GitHubBackup;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    public class DialogueBackupManager : EditorWindow
    {
        private const string BackupFilePattern = @"\.backup_\d{2}-\d{2}-\d{2}_\d{2}\.\d{2}(_\d+)?$";
        private const string AssetExtension = ".asset";
        private ListView _taskListView;
        private List<BackupTask> _tasks = new List<BackupTask>();
        private const string BackupSubfolderName = "Backups";
        private Button _pushAllButton;
        private Button _pushSelectedButton;

        // Кэш для настроек, чтобы не загружать их каждый раз
        private DialogueSettingsData _cachedSettings;

        [MenuItem("Dialog System/Backup Manager")]
        public static void ShowWindow()
        {
            var window = GetWindow<DialogueBackupManager>("Backup Manager");
            window.minSize = new Vector2(600, 400);
        }

        private void CreateGUI()
        {
            rootVisualElement.Clear();
            rootVisualElement.style.paddingLeft = 15;
            rootVisualElement.style.paddingRight = 15;
            rootVisualElement.style.paddingTop = 15;
            rootVisualElement.style.paddingBottom = 15;
            rootVisualElement.style.backgroundColor = new Color(0.13f, 0.13f, 0.13f);

            _cachedSettings = LoadSettings();

            CreateDragDropZone();
            CreateToolbar();
            CreateListView();

            GitHubBackupSyncInitializer.OnSyncStateChanged += RefreshTaskList;
            UpdateToolbarState();
        }

        private void OnDestroy()
        {
            GitHubBackupSyncInitializer.OnSyncStateChanged -= RefreshTaskList;
        }

        private void RefreshTaskList()
        {
            _cachedSettings = LoadSettings();
            _taskListView?.RefreshItems();
            UpdateToolbarState();
        }

        private void CreateDragDropZone()
        {
            var dragDropZone = new VisualElement
            {
                style = {
                    height = 70,
                    backgroundColor = new Color(0.18f, 0.18f, 0.18f),
                    borderTopLeftRadius = 8,
                    borderTopRightRadius = 8,
                    borderBottomLeftRadius = 8,
                    borderBottomRightRadius = 8,
                    justifyContent = Justify.Center,
                    alignItems = Align.Center,
                    marginBottom = 12,
                    borderLeftWidth = 2,
                    borderRightWidth = 2,
                    borderTopWidth = 2,
                    borderBottomWidth = 2,
                    borderLeftColor = new Color(0.3f, 0.3f, 0.3f),
                    borderRightColor = new Color(0.3f, 0.3f, 0.3f),
                    borderTopColor = new Color(0.3f, 0.3f, 0.3f),
                    borderBottomColor = new Color(0.3f, 0.3f, 0.3f)
                }
            };

            var label = new Label("📂 Drag & Drop .asset or .backup files here")
            {
                style = {
                    color = new Color(0.7f, 0.7f, 0.7f),
                    fontSize = 13,
                    unityTextAlign = TextAnchor.MiddleCenter,
                    unityFontStyleAndWeight = FontStyle.Bold
                }
            };

            dragDropZone.Add(label);
            dragDropZone.RegisterCallback<DragUpdatedEvent>(OnDragUpdated);
            dragDropZone.RegisterCallback<DragPerformEvent>(OnDragPerform);
            rootVisualElement.Add(dragDropZone);
        }

        private void CreateToolbar()
        {
            var toolbar = new VisualElement
            {
                style = {
                    flexDirection = FlexDirection.Row,
                    marginBottom = 12,
                    paddingTop = 8,
                    paddingBottom = 8,
                    paddingLeft = 10,
                    paddingRight = 10,
                    backgroundColor = new Color(0.2f, 0.2f, 0.2f),
                    borderTopLeftRadius = 6,
                    borderTopRightRadius = 6,
                    borderBottomLeftRadius = 6,
                    borderBottomRightRadius = 6
                }
            };

            var githubLabel = new Label("GitHub:")
            {
                style = {
                    fontSize = 11,
                    color = new Color(0.8f, 0.8f, 0.8f),
                    unityTextAlign = TextAnchor.MiddleLeft,
                    marginRight = 12,
                    unityFontStyleAndWeight = FontStyle.Bold
                }
            };
            toolbar.Add(githubLabel);

            _pushAllButton = new Button(PushAllToGitHub)
            {
                text = "✅ Push All",
                tooltip = "Send all unsynced backups to GitHub",
                style = {
                    flexGrow = 1,
                    height = 32,
                    marginRight = 6,
                    fontSize = 12,
                    unityFontStyleAndWeight = FontStyle.Bold,
                    backgroundColor = new Color(0.25f, 0.5f, 0.35f),
                    color = Color.white,
                    borderTopLeftRadius = 4,
                    borderTopRightRadius = 4,
                    borderBottomLeftRadius = 4,
                    borderBottomRightRadius = 4
                }
            };
            toolbar.Add(_pushAllButton);

            _pushSelectedButton = new Button(PushSelectedToGitHub)
            {
                text = "☑️ Push Selected",
                tooltip = "Send only checked backups to GitHub",
                style = {
                    flexGrow = 1,
                    height = 32,
                    fontSize = 12,
                    unityFontStyleAndWeight = FontStyle.Bold,
                    backgroundColor = new Color(0.35f, 0.45f, 0.6f),
                    color = Color.white,
                    borderTopLeftRadius = 4,
                    borderTopRightRadius = 4,
                    borderBottomLeftRadius = 4,
                    borderBottomRightRadius = 4
                }
            };
            toolbar.Add(_pushSelectedButton);

            rootVisualElement.Add(toolbar);
        }

        private void CreateListView()
        {
            _taskListView = new ListView
            {
                itemsSource = _tasks,
                makeItem = CreateTaskItem,
                bindItem = BindTaskItem,
                fixedItemHeight = 170,
                style = { flexGrow = 1 }
            };
            rootVisualElement.Add(_taskListView);
        }

        private VisualElement CreateTaskItem()
        {
            var container = new VisualElement
            {
                style = {
                    flexDirection = FlexDirection.Row,
                    paddingTop = 14,
                    paddingBottom = 14,
                    paddingLeft = 14,
                    paddingRight = 14,
                    backgroundColor = new Color(0.2f, 0.2f, 0.2f),
                    borderTopLeftRadius = 6,
                    borderTopRightRadius = 6,
                    borderBottomLeftRadius = 6,
                    borderBottomRightRadius = 6,
                    borderBottomWidth = 2,
                    borderBottomColor = new Color(0.13f, 0.13f, 0.13f, 1f)
                }
            };

            var checkbox = new Toggle
            {
                name = "Checkbox",
                style = {
                    alignSelf = Align.FlexStart,
                    marginRight = 12,
                    marginTop = 2
                }
            };
            container.Add(checkbox);

            var mainPanel = new VisualElement { style = { flexGrow = 1 } };

            var nameLabel = new Label { name = "NameLabel", style = { fontSize = 13, unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 4, color = Color.white } };
            var metaLabel = new Label { name = "MetaLabel", style = { fontSize = 10, color = new Color(0.65f, 0.65f, 0.65f), marginBottom = 6 } };
            var syncStatusLabel = new Label { name = "SyncStatusLabel", style = { fontSize = 11, marginBottom = 8, unityFontStyleAndWeight = FontStyle.Bold } };

            var fieldContainer = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, marginBottom = 8, paddingTop = 6, paddingBottom = 6, paddingLeft = 8, paddingRight = 8, backgroundColor = new Color(0.16f, 0.16f, 0.16f), borderTopLeftRadius = 4, borderTopRightRadius = 4, borderBottomLeftRadius = 4, borderBottomRightRadius = 4 } };
            var fieldLabel = new Label("Target:") { name = "FieldLabel", style = { fontSize = 11, marginRight = 8, width = 90, color = new Color(0.75f, 0.75f, 0.75f) } };
            var targetNameField = new Unity.AppUI.UI.TextField { name = "TargetField", style = { fontSize = 11, flexGrow = 1, color = Color.white } };
            fieldContainer.Add(fieldLabel);
            fieldContainer.Add(targetNameField);

            var buttonRow = new VisualElement { style = { flexDirection = FlexDirection.Row, marginTop = 2 } };

            var btn1 = new Unity.AppUI.UI.Button
            {
                name = "Btn1",
                style = {
                    flexGrow = 1,
                    height = 28,
                    marginRight = 4,
                    fontSize = 11,
                    unityFontStyleAndWeight = FontStyle.Bold,
                    borderTopLeftRadius = 4,
                    borderTopRightRadius = 4,
                    borderBottomLeftRadius = 4,
                    borderBottomRightRadius = 4,
                    alignItems = Align.Center,
                    justifyContent = Justify.Center
                }
            };
            var btn1Label = new Label
            {
                name = "Btn1Label",
                style = {
                    unityTextAlign = TextAnchor.MiddleCenter,
                    color = Color.white,
                    alignSelf = Align.Center,
                    flexGrow = 1
                }
            };
            btn1.Add(btn1Label);

            var btn2 = new Unity.AppUI.UI.Button
            {
                name = "Btn2",
                style = {
                    flexGrow = 1,
                    height = 28,
                    marginRight = 4,
                    fontSize = 11,
                    unityFontStyleAndWeight = FontStyle.Bold,
                    borderTopLeftRadius = 4,
                    borderTopRightRadius = 4,
                    borderBottomLeftRadius = 4,
                    borderBottomRightRadius = 4,
                    alignItems = Align.Center,
                    justifyContent = Justify.Center
                }
            };
            var btn2Label = new Label
            {
                name = "Btn2Label",
                style = {
                    unityTextAlign = TextAnchor.MiddleCenter,
                    color = Color.white,
                    alignSelf = Align.Center,
                    flexGrow = 1
                }
            };
            btn2.Add(btn2Label);

            var btnPush = new Unity.AppUI.UI.Button
            {
                name = "BtnPush",
                style = {
                    flexGrow = 1,
                    height = 28,
                    fontSize = 11,
                    unityFontStyleAndWeight = FontStyle.Bold,
                    borderTopLeftRadius = 4,
                    borderTopRightRadius = 4,
                    borderBottomLeftRadius = 4,
                    borderBottomRightRadius = 4,
                    alignItems = Align.Center,
                    justifyContent = Justify.Center
                }
            };
            var btnPushLabel = new Label
            {
                name = "BtnPushLabel",
                style = {
                    unityTextAlign = TextAnchor.MiddleCenter,
                    color = Color.white,
                    alignSelf = Align.Center,
                    flexGrow = 1
                }
            };
            btnPush.Add(btnPushLabel);

            buttonRow.Add(btn1);
            buttonRow.Add(btn2);
            buttonRow.Add(btnPush);

            mainPanel.Add(nameLabel);
            mainPanel.Add(metaLabel);
            mainPanel.Add(syncStatusLabel);
            mainPanel.Add(fieldContainer);
            mainPanel.Add(buttonRow);

            var removeBtn = new Unity.AppUI.UI.Button
            {
                name = "RemoveBtn",
                style = {
                    width = 28,
                    height = 28,
                    alignSelf = Align.FlexStart,
                    marginLeft = 8,
                    alignItems = Align.Center,
                    justifyContent = Justify.Center
                }
            };
            var removeLabel = new Label("✕")
            {
                style = {
                    unityTextAlign = TextAnchor.MiddleCenter,
                    color = new Color(0.7f, 0.7f, 0.7f),
                    fontSize = 14,
                    alignSelf = Align.Center,
                    flexGrow = 1
                }
            };
            removeBtn.Add(removeLabel);

            container.Add(mainPanel);
            container.Add(removeBtn);

            return container;
        }

        private void BindTaskItem(VisualElement element, int index)
        {
            if (index < 0 || index >= _tasks.Count) return;

            var task = _tasks[index];
            element.userData = task.FilePath;

            var checkbox = element.Q<Toggle>("Checkbox");
            var nameLabel = element.Q<Label>("NameLabel");
            var metaLabel = element.Q<Label>("MetaLabel");
            var syncStatusLabel = element.Q<Label>("SyncStatusLabel");
            var fieldLabel = element.Q<Label>("FieldLabel");
            var targetField = element.Q<Unity.AppUI.UI.TextField>("TargetField");
            var btn1 = element.Q<Unity.AppUI.UI.Button>("Btn1");
            var btn1Label = element.Q<Label>("Btn1Label");
            var btn2 = element.Q<Unity.AppUI.UI.Button>("Btn2");
            var btn2Label = element.Q<Label>("Btn2Label");
            var btnPush = element.Q<Unity.AppUI.UI.Button>("BtnPush");
            var btnPushLabel = element.Q<Label>("BtnPushLabel");
            var removeBtn = element.Q<Unity.AppUI.UI.Button>("RemoveBtn");

            // КРИТИЧЕСКОЕ ИСПРАВЛЕНИЕ: Удаляем старые обработчики перед добавлением новых
            ClearCallbacks(element);

            if (checkbox != null)
            {
                checkbox.SetValueWithoutNotify(task.IsSelected);

                EventCallback<ChangeEvent<bool>> checkboxCallback = evt =>
                {
                    var filePath = (string)element.userData;
                    var idx = _tasks.FindIndex(t => t.FilePath == filePath);
                    if (idx >= 0)
                    {
                        var t = _tasks[idx];
                        t.IsSelected = evt.newValue;
                        _tasks[idx] = t;
                    }
                    UpdateToolbarState();
                };

                checkbox.RegisterValueChangedCallback(checkboxCallback);
                element.userData = new ElementCallbacks
                {
                    CheckboxCallback = checkboxCallback,
                    FilePath = task.FilePath
                };
            }

            if (nameLabel != null)
            {
                nameLabel.text = Path.GetFileName(task.FilePath);
                nameLabel.style.color = task.IsBackup ? new Color(0.7f, 0.85f, 1f) : new Color(1f, 0.9f, 0.7f);
            }

            if (metaLabel != null)
            {
                string typeIcon = task.IsBackup ? "💾" : "📄";
                metaLabel.text = $"{typeIcon} Type: {(task.IsBackup ? "Backup" : "Original")} | Size: {task.SizeKB:F1} KB | Modified: {task.LastWrite:HH:mm:ss dd.MM.yyyy}";
            }

            if (syncStatusLabel != null)
            {
                if (task.IsBackup)
                {
                    if (_cachedSettings != null && _cachedSettings.GitHubBackup.EnableGitHubSync)
                    {
                        var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                        var relativePath = Path.GetRelativePath(projectRoot, task.FilePath).Replace("\\", "/");
                        var entry = GitHubBackupSyncInitializer.GetEntryStatus(relativePath);

                        if (entry == null)
                        {
                            syncStatusLabel.text = "➖ Not synced";
                            syncStatusLabel.style.color = new Color(0.6f, 0.6f, 0.6f);
                        }
                        else if (entry.status == "synced")
                        {
                            syncStatusLabel.text = "✅ Synced";
                            syncStatusLabel.style.color = new Color(0.5f, 0.9f, 0.5f);
                        }
                        else if (entry.status == "pending")
                        {
                            syncStatusLabel.text = "⏳ Pending";
                            syncStatusLabel.style.color = new Color(1f, 0.85f, 0.4f);
                        }
                        else if (entry.status == "failed")
                        {
                            syncStatusLabel.text = "⚠️ Failed";
                            syncStatusLabel.style.color = new Color(1f, 0.5f, 0.5f);
                        }
                    }
                    else
                    {
                        syncStatusLabel.text = "🔒 GitHub sync disabled";
                        syncStatusLabel.style.color = new Color(0.5f, 0.5f, 0.5f);
                    }
                }
                else
                {
                    syncStatusLabel.text = "";
                }
            }

            if (targetField != null)
            {
                targetField.value = task.TargetName;

                EventCallback<ChangeEvent<string>> targetFieldCallback = evt =>
                {
                    var filePath = (string)element.userData;
                    var idx = _tasks.FindIndex(t => t.FilePath == filePath);
                    if (idx >= 0)
                    {
                        var t = _tasks[idx];
                        t.TargetName = evt.newValue;
                        _tasks[idx] = t;
                    }
                };

                targetField.RegisterValueChangedCallback(targetFieldCallback);

                if (element.userData is ElementCallbacks callbacks)
                {
                    callbacks.TargetFieldCallback = targetFieldCallback;
                }
            }

            if (task.IsBackup)
            {
                if (checkbox != null) checkbox.style.display = DisplayStyle.Flex;

                if (fieldLabel != null) fieldLabel.text = "Restore as:";

                if (btn1 != null && btn1Label != null)
                {
                    btn1Label.text = "💾 Save as New";
                    btn1.style.backgroundColor = new Color(0.3f, 0.5f, 0.7f);

                    Action btn1Action = () => ExecuteRestore(task, false);
                    btn1.clicked += btn1Action;

                    if (element.userData is ElementCallbacks callbacks)
                    {
                        callbacks.Btn1Action = btn1Action;
                    }
                }

                if (btn2 != null && btn2Label != null)
                {
                    bool originalExists = File.Exists(task.DetectedOriginalPath);
                    btn2Label.text = originalExists ? "🔄 Overwrite" : "❌ Not Found";
                    btn2.style.backgroundColor = originalExists ? new Color(0.7f, 0.5f, 0.3f) : new Color(0.4f, 0.4f, 0.4f);

                    Action btn2Action = () => ExecuteRestore(task, true);
                    btn2.clicked += btn2Action;

                    if (element.userData is ElementCallbacks callbacks)
                    {
                        callbacks.Btn2Action = btn2Action;
                    }
                }

                if (btnPush != null && btnPushLabel != null)
                {
                    btnPushLabel.text = "📤 Push";
                    bool githubReady = IsGitHubConfigured();
                    bool isSynced = false;
                    if (githubReady)
                    {
                        var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                        var relativePath = Path.GetRelativePath(projectRoot, task.FilePath).Replace("\\", "/");
                        var entry = GitHubBackupSyncInitializer.GetEntryStatus(relativePath);
                        isSynced = entry != null && entry.status == "synced";
                    }
                    btnPush.SetEnabled(githubReady && !isSynced);
                    btnPush.style.backgroundColor = (githubReady && !isSynced) ? new Color(0.4f, 0.6f, 0.4f) : new Color(0.35f, 0.35f, 0.35f);

                    if (!githubReady)
                        btnPush.tooltip = "GitHub sync is disabled or PAT not configured";
                    else if (isSynced)
                        btnPush.tooltip = "Already synced";
                    else
                        btnPush.tooltip = "Send this backup to GitHub";

                    Action btnPushAction = () => PushSingleToGitHub(task);
                    btnPush.clicked += btnPushAction;

                    if (element.userData is ElementCallbacks callbacks)
                    {
                        callbacks.BtnPushAction = btnPushAction;
                    }
                }
            }
            else
            {
                if (checkbox != null) checkbox.style.display = DisplayStyle.None;

                if (fieldLabel != null) fieldLabel.text = "Backup suffix:";

                if (btn1 != null && btn1Label != null)
                {
                    btn1Label.text = "📦 Create Backup";
                    btn1.style.backgroundColor = new Color(0.4f, 0.65f, 0.4f);

                    Action btn1Action = () => ExecuteBackup(task);
                    btn1.clicked += btn1Action;

                    if (element.userData is ElementCallbacks callbacks)
                    {
                        callbacks.Btn1Action = btn1Action;
                    }
                }

                if (btn2 != null) btn2.style.display = DisplayStyle.None;
                if (btnPush != null) btnPush.style.display = DisplayStyle.None;
            }

            if (removeBtn != null)
            {
                Action removeAction = () =>
                {
                    var filePath = (string)element.userData;
                    var idx = _tasks.FindIndex(t => t.FilePath == filePath);
                    if (idx >= 0) _tasks.RemoveAt(idx);
                    _taskListView.RefreshItems();
                    UpdateToolbarState();
                };

                removeBtn.clicked += removeAction;

                if (element.userData is ElementCallbacks callbacks)
                {
                    callbacks.RemoveAction = removeAction;
                }
            }
        }

        private void ClearCallbacks(VisualElement element)
        {
            if (element.userData is ElementCallbacks callbacks)
            {
                var checkbox = element.Q<Toggle>("Checkbox");
                var targetField = element.Q<Unity.AppUI.UI.TextField>("TargetField");
                var btn1 = element.Q<Unity.AppUI.UI.Button>("Btn1");
                var btn2 = element.Q<Unity.AppUI.UI.Button>("Btn2");
                var btnPush = element.Q<Unity.AppUI.UI.Button>("BtnPush");
                var removeBtn = element.Q<Unity.AppUI.UI.Button>("RemoveBtn");

                if (checkbox != null && callbacks.CheckboxCallback != null)
                    checkbox.UnregisterValueChangedCallback(callbacks.CheckboxCallback);

                if (targetField != null && callbacks.TargetFieldCallback != null)
                    targetField.UnregisterValueChangedCallback(callbacks.TargetFieldCallback);

                if (btn1 != null && callbacks.Btn1Action != null)
                    btn1.clicked -= callbacks.Btn1Action;

                if (btn2 != null && callbacks.Btn2Action != null)
                    btn2.clicked -= callbacks.Btn2Action;

                if (btnPush != null && callbacks.BtnPushAction != null)
                    btnPush.clicked -= callbacks.BtnPushAction;

                if (removeBtn != null && callbacks.RemoveAction != null)
                    removeBtn.clicked -= callbacks.RemoveAction;
            }
        }

        private class ElementCallbacks
        {
            public string FilePath;
            public EventCallback<ChangeEvent<bool>> CheckboxCallback;
            public EventCallback<ChangeEvent<string>> TargetFieldCallback;
            public Action Btn1Action;
            public Action Btn2Action;
            public Action BtnPushAction;
            public Action RemoveAction;
        }

        private void UpdateToolbarState()
        {
            _cachedSettings = LoadSettings();
            bool githubReady = IsGitHubConfigured();
            bool syncEnabled = _cachedSettings != null && _cachedSettings.GitHubBackup.EnableGitHubSync;
            bool hasPat = GitHubBackupCredentials.HasPAT();

            int unsyncedCount = GetUnsyncedBackupCount();
            int selectedUnsyncedCount = GetSelectedUnsyncedBackupCount();

            if (_pushAllButton != null)
            {
                _pushAllButton.SetEnabled(githubReady && unsyncedCount > 0);
                if (!syncEnabled)
                    _pushAllButton.tooltip = "GitHub sync is disabled";
                else if (!hasPat)
                    _pushAllButton.tooltip = "GitHub PAT not configured";
                else if (unsyncedCount == 0)
                    _pushAllButton.tooltip = "No unsynced backups";
                else
                    _pushAllButton.tooltip = $"Send {unsyncedCount} unsynced backup(s) to GitHub";
                _pushAllButton.text = $"✅ Push All ({unsyncedCount})";
            }

            if (_pushSelectedButton != null)
            {
                _pushSelectedButton.SetEnabled(githubReady && selectedUnsyncedCount > 0);
                if (!syncEnabled)
                    _pushSelectedButton.tooltip = "GitHub sync is disabled";
                else if (!hasPat)
                    _pushSelectedButton.tooltip = "GitHub PAT not configured";
                else if (_tasks.All(t => !t.IsSelected))
                    _pushSelectedButton.tooltip = "No backups selected";
                else if (selectedUnsyncedCount == 0)
                    _pushSelectedButton.tooltip = "All selected backups already synced";
                else
                    _pushSelectedButton.tooltip = $"Send {selectedUnsyncedCount} selected unsynced backup(s) to GitHub";
                _pushSelectedButton.text = $"☑️ Push Selected ({selectedUnsyncedCount})";
            }
        }

        private bool IsGitHubConfigured()
        {
            if (_cachedSettings == null || !_cachedSettings.GitHubBackup.EnableGitHubSync) return false;
            if (!GitHubBackupCredentials.HasPAT()) return false;
            if (string.IsNullOrEmpty(_cachedSettings.GitHubBackup.RepositoryUrl)) return false;
            return true;
        }

        private int GetUnsyncedBackupCount()
        {
            int count = 0;
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            foreach (var task in _tasks)
            {
                if (!task.IsBackup) continue;
                var relativePath = Path.GetRelativePath(projectRoot, task.FilePath).Replace("\\", "/");
                var entry = GitHubBackupSyncInitializer.GetEntryStatus(relativePath);
                if (entry == null || entry.status != "synced")
                    count++;
            }
            return count;
        }

        private int GetSelectedUnsyncedBackupCount()
        {
            int count = 0;
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            foreach (var task in _tasks)
            {
                if (!task.IsBackup || !task.IsSelected) continue;
                var relativePath = Path.GetRelativePath(projectRoot, task.FilePath).Replace("\\", "/");
                var entry = GitHubBackupSyncInitializer.GetEntryStatus(relativePath);
                if (entry == null || entry.status != "synced")
                    count++;
            }
            return count;
        }

        private void PushAllToGitHub()
        {
            var paths = new List<string>();
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            foreach (var task in _tasks)
            {
                if (!task.IsBackup) continue;
                var relativePath = Path.GetRelativePath(projectRoot, task.FilePath).Replace("\\", "/");
                var entry = GitHubBackupSyncInitializer.GetEntryStatus(relativePath);
                if (entry == null || entry.status != "synced")
                    paths.Add(task.FilePath);
            }
            if (paths.Count > 0)
            {
                GitHubBackupSyncInitializer.EnqueueMultipleBackups(paths.ToArray());
                CUL.Log($"[GitHubBackup] Enqueued {paths.Count} backup(s) for batch push");
            }
        }

        private void PushSelectedToGitHub()
        {
            var paths = new List<string>();
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            foreach (var task in _tasks)
            {
                if (!task.IsBackup || !task.IsSelected) continue;
                var relativePath = Path.GetRelativePath(projectRoot, task.FilePath).Replace("\\", "/");
                var entry = GitHubBackupSyncInitializer.GetEntryStatus(relativePath);
                if (entry == null || entry.status != "synced")
                    paths.Add(task.FilePath);
            }
            if (paths.Count > 0)
            {
                GitHubBackupSyncInitializer.EnqueueMultipleBackups(paths.ToArray());
                CUL.Log($"[GitHubBackup] Enqueued {paths.Count} selected backup(s) for batch push");
            }
        }

        private void PushSingleToGitHub(BackupTask task)
        {
            if (!task.IsBackup) return;
            GitHubBackupSyncInitializer.EnqueueMultipleBackups(new[] { task.FilePath });
            CUL.Log($"[GitHubBackup] Enqueued single backup: {Path.GetFileName(task.FilePath)}");
        }

        private void OnDragUpdated(DragUpdatedEvent evt)
        {
            if (DragAndDrop.paths.Length > 0)
            {
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
                evt.StopPropagation();
            }
        }

        private void OnDragPerform(DragPerformEvent evt)
        {
            DragAndDrop.AcceptDrag();
            evt.StopPropagation();

            int addedCount = 0;
            int skippedDuplicates = 0;

            foreach (var path in DragAndDrop.paths)
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) continue;

                string fileName = Path.GetFileName(path);
                bool isBackup = Regex.IsMatch(fileName, BackupFilePattern);
                bool isAsset = fileName.EndsWith(AssetExtension, StringComparison.OrdinalIgnoreCase);

                if (!isBackup && !isAsset) continue;

                if (_tasks.Any(t => t.FilePath == path))
                {
                    skippedDuplicates++;
                    continue;
                }

                var fileInfo = new FileInfo(path);
                string baseName = Path.GetFileNameWithoutExtension(path);
                string targetName = isBackup ? $"{baseName}{AssetExtension}" : "1";
                string detectedOriginal = isBackup ? Path.Combine(Path.GetDirectoryName(path), $"{baseName}{AssetExtension}") : string.Empty;

                _tasks.Add(new BackupTask
                {
                    FilePath = path,
                    IsBackup = isBackup,
                    TargetName = targetName,
                    DetectedOriginalPath = detectedOriginal,
                    LastWrite = fileInfo.LastWriteTime,
                    SizeKB = fileInfo.Length / 1024.0,
                    IsSelected = false
                });
                addedCount++;
            }

            if (skippedDuplicates > 0)
            {
                CUL.LogWarning($"[BackupManager] Skipped {skippedDuplicates} duplicate file(s) already in the list.");
            }

            _taskListView.RefreshItems();
            UpdateToolbarState();
        }

        private void ExecuteRestore(BackupTask task, bool overwrite)
        {
            if (string.IsNullOrEmpty(task.TargetName))
            {
                CUL.LogError("Target name cannot be empty.");
                return;
            }

            string dir = Path.GetDirectoryName(task.FilePath);
            string targetPath = Path.Combine(dir, task.TargetName);

            if (!task.TargetName.EndsWith(AssetExtension, StringComparison.OrdinalIgnoreCase))
                targetPath += AssetExtension;

            if (overwrite && File.Exists(targetPath))
            {
                if (!EditorUtility.DisplayDialog("Confirm Overwrite",
                    $"File '{Path.GetFileName(targetPath)}' already exists. Overwrite it? This cannot be undone.",
                    "Yes, Overwrite", "Cancel"))
                    return;
            }
            else if (!overwrite && File.Exists(targetPath))
            {
                CUL.LogError($"Cannot save as new: '{Path.GetFileName(targetPath)}' already exists.");
                return;
            }

            try
            {
                AssetDatabase.StartAssetEditing();
                File.Copy(task.FilePath, targetPath, overwrite: true);

                string targetMetaPath = targetPath + ".meta";
                if (File.Exists(targetMetaPath))
                    File.Delete(targetMetaPath);

                AssetDatabase.StopAssetEditing();
                AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

                var restoredAsset = AssetDatabase.LoadAssetAtPath<DialogueContainer>(targetPath);
                if (restoredAsset != null)
                {
                    string correctName = Path.GetFileNameWithoutExtension(targetPath);
                    if (restoredAsset.name != correctName)
                    {
                        restoredAsset.name = correctName;
                        EditorUtility.SetDirty(restoredAsset);
                        AssetDatabase.SaveAssetIfDirty(restoredAsset);
                    }
                }

                CUL.Success($"Successfully restored: {Path.GetFileName(targetPath)}");
                _tasks.Remove(task);
                _taskListView.RefreshItems();
                UpdateToolbarState();
            }
            catch (Exception ex)
            {
                AssetDatabase.StopAssetEditing();
                CUL.LogError($"Failed to restore backup: {ex.Message}");
            }
        }

        private void ExecuteBackup(BackupTask task)
        {
            if (string.IsNullOrEmpty(task.TargetName))
            {
                CUL.LogError("Backup name/suffix cannot be empty.");
                return;
            }

            string originalDir = Path.GetDirectoryName(task.FilePath);
            string backupDir = Path.Combine(originalDir, BackupSubfolderName);

            if (!Directory.Exists(backupDir))
            {
                try { Directory.CreateDirectory(backupDir); }
                catch (Exception ex) { CUL.LogError($"Failed to create backup directory: {ex.Message}"); return; }
            }

            string baseName = Path.GetFileNameWithoutExtension(task.FilePath);
            var now = DateTime.Now;
            string timestamp = now.ToString("yy-MM-dd_HH.mm");
            string backupFileName = $"{baseName}.backup_{timestamp}";
            string targetPath = Path.Combine(backupDir, backupFileName);

            int conflictIndex = 2;
            while (File.Exists(targetPath))
            {
                backupFileName = $"{baseName}.backup_{timestamp}_{conflictIndex}";
                targetPath = Path.Combine(backupDir, backupFileName);
                conflictIndex++;
            }

            try
            {
                File.Copy(task.FilePath, targetPath, overwrite: false);
                AssetDatabase.Refresh();
                CUL.Success($"Successfully created backup: {targetPath}");

                _cachedSettings = LoadSettings();
                if (_cachedSettings != null && _cachedSettings.GitHubBackup.EnableGitHubSync)
                    GitHubBackupSyncInitializer.EnqueueBackup(targetPath);

                _tasks.Remove(task);
                _taskListView.RefreshItems();
                UpdateToolbarState();
            }
            catch (Exception ex)
            {
                CUL.LogError($"Failed to create backup: {ex.Message}");
            }
        }

        private DialogueSettingsData LoadSettings()
        {
            var guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
            if (guids.Length > 0)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(path);
            }
            return null;
        }

        private struct BackupTask
        {
            public string FilePath;
            public bool IsBackup;
            public string TargetName;
            public string DetectedOriginalPath;
            public DateTime LastWrite;
            public double SizeKB;
            public bool IsSelected;
        }
    }
}
#endif