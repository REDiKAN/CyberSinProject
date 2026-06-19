#if UNITY_EDITOR
using CustomLogger;
using DialogueSystem.Editor.GitHubBackup;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Unity.AppUI.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    public class DialogueBackupManager : EditorWindow
    {
        private const string BackupFilePattern = @"\.backup\d+_\d{8}_\d{6}_\d{3}$";
        private const string AssetExtension = ".asset";
        private ListView _taskListView;
        private List<BackupTask> _tasks = new List<BackupTask>();
        private const string BackupSubfolderName = "Backups";

        [UnityEditor.MenuItem("Dialog System/Backup Manager")]
        public static void ShowWindow()
        {
            var window = GetWindow<DialogueBackupManager>("Backup Manager");
            window.minSize = new Vector2(600, 400);
        }

        private void CreateGUI()
        {
            rootVisualElement.Clear();
            rootVisualElement.style.paddingLeft = 10;
            rootVisualElement.style.paddingRight = 10;
            rootVisualElement.style.paddingTop = 10;
            rootVisualElement.style.paddingBottom = 10;
            CreateDragDropZone();
            CreateListView();
            GitHubBackupSyncInitializer.OnSyncStateChanged += RefreshTaskList;
        }

        private void OnDestroy()
        {
            GitHubBackupSyncInitializer.OnSyncStateChanged -= RefreshTaskList;
        }

        private void RefreshTaskList()
        {
            _taskListView?.RefreshItems();
        }

        private void CreateDragDropZone()
        {
            var dragDropZone = new VisualElement
            {
                style = {
                    minHeight = 80,
                    backgroundColor = new Color(0.15f, 0.15f, 0.15f, 0.8f),
                    borderTopLeftRadius = 6,
                    borderTopRightRadius = 6,
                    borderBottomLeftRadius = 6,
                    borderBottomRightRadius = 6,
                    justifyContent = Justify.Center,
                    alignItems = Align.Center,
                    marginBottom = 15,
                }
            };
            var label = new Label("Drag & Drop .asset or .backup files here")
            {
                style = { color = Color.gray, fontSize = 14, unityTextAlign = TextAnchor.MiddleCenter }
            };
            dragDropZone.Add(label);
            dragDropZone.RegisterCallback<DragUpdatedEvent>(OnDragUpdated);
            dragDropZone.RegisterCallback<DragPerformEvent>(OnDragPerform);
            rootVisualElement.Add(dragDropZone);
        }

        private void CreateListView()
        {
            _taskListView = new ListView
            {
                itemsSource = _tasks,
                makeItem = CreateTaskItem,
                bindItem = BindTaskItem,
                fixedItemHeight = 110,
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
                    marginBottom = 5,
                    backgroundColor = new Color(0.2f, 0.2f, 0.2f),
                    borderTopLeftRadius = 4,
                    borderTopRightRadius = 4,
                    borderBottomLeftRadius = 4,
                    borderBottomRightRadius = 4
                }
            };
            var leftPanel = new VisualElement { style = { flexGrow = 1, marginRight = 10 } };
            var nameLabel = new Label { name = "NameLabel", style = { fontSize = 12, unityFontStyleAndWeight = FontStyle.Bold, marginBottom = 4 } };
            var metaLabel = new Label { name = "MetaLabel", style = { fontSize = 10, color = Color.gray, marginBottom = 8 } };
            var syncStatusLabel = new Label { name = "SyncStatusLabel", style = { fontSize = 10, marginBottom = 8 } };
            var fieldContainer = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, marginBottom = 8 } };
            var fieldLabel = new Label("Target:") { name = "FieldLabel", style = { fontSize = 11, marginRight = 5, width = 100 } };
            var targetNameField = new Unity.AppUI.UI.TextField { name = "TargetField", style = { fontSize = 11, flexGrow = 1 } };
            fieldContainer.Add(fieldLabel);
            fieldContainer.Add(targetNameField);
            var buttonRow = new VisualElement { style = { flexDirection = FlexDirection.Row, marginTop = 4 } };
            var btn1 = new Unity.AppUI.UI.Button { name = "Btn1", style = { flexGrow = 1, height = 24, marginRight = 4 } };
            var btn1Label = new Label { name = "Btn1Label", style = { unityTextAlign = TextAnchor.MiddleCenter } };
            btn1.Add(btn1Label);
            var btn2 = new Unity.AppUI.UI.Button { name = "Btn2", style = { flexGrow = 1, height = 24 } };
            var btn2Label = new Label { name = "Btn2Label", style = { unityTextAlign = TextAnchor.MiddleCenter } };
            btn2.Add(btn2Label);
            buttonRow.Add(btn1);
            buttonRow.Add(btn2);
            leftPanel.Add(nameLabel);
            leftPanel.Add(metaLabel);
            leftPanel.Add(syncStatusLabel);
            leftPanel.Add(fieldContainer);
            leftPanel.Add(buttonRow);
            var removeBtn = new Unity.AppUI.UI.Button { name = "RemoveBtn", style = { width = 24, height = 24, alignSelf = Align.FlexStart, marginLeft = 4 } };
            var removeLabel = new Label("✕") { style = { unityTextAlign = TextAnchor.MiddleCenter } };
            removeBtn.Add(removeLabel);
            container.Add(leftPanel);
            container.Add(removeBtn);
            return container;
        }

        private void BindTaskItem(VisualElement element, int index)
        {
            if (index < 0 || index >= _tasks.Count) return;
            var task = _tasks[index];
            var nameLabel = element.Q<Label>("NameLabel");
            var metaLabel = element.Q<Label>("MetaLabel");
            var syncStatusLabel = element.Q<Label>("SyncStatusLabel");
            var fieldLabel = element.Q<Label>("FieldLabel");
            var targetField = element.Q<Unity.AppUI.UI.TextField>("TargetField");
            var btn1 = element.Q<Unity.AppUI.UI.Button>("Btn1");
            var btn1Label = element.Q<Label>("Btn1Label");
            var btn2 = element.Q<Unity.AppUI.UI.Button>("Btn2");
            var btn2Label = element.Q<Label>("Btn2Label");
            var removeBtn = element.Q<Unity.AppUI.UI.Button>("RemoveBtn");
            if (nameLabel != null) nameLabel.text = Path.GetFileName(task.FilePath);
            if (metaLabel != null) metaLabel.text = $"Type: {(task.IsBackup ? "Backup" : "Original")} | Size: {task.SizeKB:F1} KB | Modified: {task.LastWrite:HH:mm:ss dd.MM.yyyy}";

            if (syncStatusLabel != null)
            {
                if (task.IsBackup)
                {
                    var settings = LoadSettings();
                    if (settings != null && settings.GitHubBackup.EnableGitHubSync)
                    {
                        var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                        var relativePath = Path.GetRelativePath(projectRoot, task.FilePath).Replace("\\", "/");
                        var entry = GitHubBackupSyncInitializer.GetEntryStatus(relativePath);

                        if (entry == null)
                        {
                            syncStatusLabel.text = "➖ Not synced";
                            syncStatusLabel.style.color = Color.gray;
                        }
                        else if (entry.status == "synced")
                        {
                            syncStatusLabel.text = "✅ Synced";
                            syncStatusLabel.style.color = new Color(0.3f, 0.9f, 0.3f);
                        }
                        else if (entry.status == "pending")
                        {
                            syncStatusLabel.text = "⏳ Pending";
                            syncStatusLabel.style.color = new Color(0.9f, 0.9f, 0.3f);
                        }
                        else if (entry.status == "failed")
                        {
                            syncStatusLabel.text = "⚠️ Failed";
                            syncStatusLabel.style.color = new Color(0.9f, 0.3f, 0.3f);
                        }
                    }
                    else
                    {
                        syncStatusLabel.text = "";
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
                targetField.RegisterValueChangedCallback(evt => task.TargetName = evt.newValue);
            }
            if (task.IsBackup)
            {
                if (fieldLabel != null) fieldLabel.text = "Target .asset Name:";
                if (btn1 != null && btn1Label != null)
                {
                    btn1Label.text = "Save as New";
                    btn1.clicked += () => ExecuteRestore(task, false);
                }
                if (btn2 != null && btn2Label != null)
                {
                    bool originalExists = File.Exists(task.DetectedOriginalPath);
                    btn2Label.text = originalExists ? "Overwrite Existing" : "Overwrite (Not Found)";
                    btn2.style.unityFontStyleAndWeight = originalExists ? FontStyle.Bold : FontStyle.Normal;
                    btn2.style.color = originalExists ? new Color(1f, 0.4f, 0.4f) : Color.gray;
                    btn2.clicked += () => ExecuteRestore(task, true);
                }
            }
            else
            {
                if (fieldLabel != null) fieldLabel.text = "Backup Suffix/Name:";
                if (btn1 != null && btn1Label != null)
                {
                    btn1Label.text = "Create Backup";
                    btn1.clicked += () => ExecuteBackup(task);
                }
                if (btn2 != null) btn2.style.display = DisplayStyle.None;
            }
            if (removeBtn != null)
            {
                removeBtn.clicked += () =>
                {
                    _tasks.RemoveAt(index);
                    _taskListView.RefreshItems();
                };
            }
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
            foreach (var path in DragAndDrop.paths)
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) continue;
                string fileName = Path.GetFileName(path);
                bool isBackup = Regex.IsMatch(fileName, BackupFilePattern);
                bool isAsset = fileName.EndsWith(AssetExtension, StringComparison.OrdinalIgnoreCase);
                if (!isBackup && !isAsset) continue;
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
                    SizeKB = fileInfo.Length / 1024.0
                });
            }
            _taskListView.RefreshItems();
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
            {
                targetPath += AssetExtension;
            }
            if (overwrite && File.Exists(targetPath))
            {
                if (!EditorUtility.DisplayDialog("Confirm Overwrite", $"File '{Path.GetFileName(targetPath)}' already exists. Overwrite it? This cannot be undone.", "Yes, Overwrite", "Cancel"))
                {
                    return;
                }
            }
            else if (!overwrite && File.Exists(targetPath))
            {
                CUL.LogError($"Cannot save as new: '{Path.GetFileName(targetPath)}' already exists. Choose a different name.");
                return;
            }
            try
            {
                AssetDatabase.StartAssetEditing();
                File.Copy(task.FilePath, targetPath, overwrite: true);
                string targetMetaPath = targetPath + ".meta";
                if (File.Exists(targetMetaPath))
                {
                    File.Delete(targetMetaPath);
                }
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
            string timestamp = now.ToString("yyyyMMdd_HHmmss");
            string milliseconds = now.ToString("fff");
            string backupFileName = $"{baseName}.backup1_{timestamp}_{milliseconds}";
            string targetPath = Path.Combine(backupDir, backupFileName);
            if (File.Exists(targetPath))
            {
                CUL.LogError($"Backup file already exists: {backupFileName}");
                return;
            }
            try
            {
                File.Copy(task.FilePath, targetPath, overwrite: false);
                AssetDatabase.Refresh();
                CUL.Success($"Successfully created backup: {targetPath}");

                var settings = LoadSettings();
                if (settings != null && settings.GitHubBackup.EnableGitHubSync)
                {
                    GitHubBackupSyncInitializer.EnqueueBackup(targetPath);
                }

                _tasks.Remove(task);
                _taskListView.RefreshItems();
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
        }
    }
}
#endif