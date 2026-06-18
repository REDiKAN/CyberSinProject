#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CustomLogger;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    [InitializeOnLoad]
    public static class AutoSaveHandler
    {
        private static bool _isInitialized = false;
        private static bool _isAutoSaving = false;
        private static double _lastAutoSaveTime = 0d;
        private static readonly Dictionary<DialogueGraph, double> _windowChangeTimes = new Dictionary<DialogueGraph, double>();
        private static readonly Dictionary<DialogueGraph, string> _windowAutoSavePaths = new Dictionary<DialogueGraph, string>();
        private static readonly Dictionary<DialogueGraph, double> _windowTimedBackupStartTimes = new Dictionary<DialogueGraph, double>();
        private static DialogueSettingsData _cachedSettings;

        private const string MarkerSessionActive = "AutoSave_SessionActive.marker";
        private const string MarkerSessionComplete = "AutoSave_SessionComplete.marker";
        private const string MarkerFilePrefix = "AutoSave_SessionActive_";
        private const string AutoSaveFilePrefix = "AutoSave_";
        private const string BackupFilePattern = @"\.backup\d+$";
        private const string BackupSubfolderName = "Backups";

        static AutoSaveHandler()
        {
            if (_isInitialized) return;
            _isInitialized = true;
            _cachedSettings = LoadSettings();
            EditorApplication.update += OnEditorUpdate;
            EditorApplication.quitting += OnUnityQuitting;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
            EditorApplication.delayCall += CheckAndOfferRecovery;
        }

        private static void OnEditorUpdate()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            _cachedSettings ??= LoadSettings();
            if (_cachedSettings == null) return;

            double now = EditorApplication.timeSinceStartup;

            if (now - _lastAutoSaveTime >= _cachedSettings.General.AutoSaveIntervalSeconds)
                PerformAutoSave(isForced: false, settings: _cachedSettings);

            if (_cachedSettings.General.AutoSaveOnGraphChange)
            {
                List<DialogueGraph> windowsToSave = null;
                foreach (var kvp in _windowChangeTimes.ToList())
                {
                    var window = kvp.Key;
                    if (window == null)
                    {
                        _windowChangeTimes.Remove(window);
                        _windowAutoSavePaths.Remove(window);
                        _windowTimedBackupStartTimes.Remove(window);
                        continue;
                    }
                    if (now - kvp.Value >= _cachedSettings.General.AutoSaveDebounceSeconds)
                    {
                        windowsToSave ??= new List<DialogueGraph>();
                        windowsToSave.Add(window);
                    }
                }

                if (windowsToSave != null)
                {
                    foreach (var window in windowsToSave)
                    {
                        AutoSaveSingleWindow(window, _cachedSettings);
                        _windowChangeTimes.Remove(window);
                    }
                }
            }

            if (_cachedSettings.General.EnableTimedBackup)
            {
                List<DialogueGraph> windowsToTimedBackup = null;
                foreach (var kvp in _windowTimedBackupStartTimes.ToList())
                {
                    var window = kvp.Key;
                    if (window == null)
                    {
                        _windowTimedBackupStartTimes.Remove(window);
                        continue;
                    }

                    if (now - kvp.Value >= _cachedSettings.General.TimedBackupIntervalSeconds)
                    {
                        windowsToTimedBackup ??= new List<DialogueGraph>();
                        windowsToTimedBackup.Add(window);
                        _windowTimedBackupStartTimes.Remove(window);
                    }
                }

                if (windowsToTimedBackup != null)
                {
                    foreach (var window in windowsToTimedBackup)
                        if (window.HasUnsavedChanges())
                            AutoSaveSingleWindow(window, _cachedSettings, forceBackup: true);
                }
            }
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                var settings = LoadSettings();
                if (settings != null && settings.General.AutoSaveOnPlayMode)
                {
                    PerformAutoSave(isForced: true, settings: settings);
                }
            }
        }

        private static void OnBeforeAssemblyReload()
        {
            if (_cachedSettings != null && _cachedSettings.General.AutoSaveOnDomainReload)
            {
                MarkAllOpenGraphsDirty();
            }
        }

        private static void OnUnityQuitting()
        {
            if (_cachedSettings != null && _cachedSettings.General.AutoSaveOnUnityClose)
            {
                MarkAllOpenGraphsDirty();
            }
            CreateSessionCompleteMarker(_cachedSettings);
        }

        private static void MarkAllOpenGraphsDirty()
        {
            var windows = FindOpenDialogueGraphs();
            foreach (var window in windows)
            {
                if (window == null || window.graphView == null) continue;
                var container = window.GetCurrentLoadedContainer();
                if (container != null)
                {
                    var saveUtility = GraphSaveUtility.GetInstance(window.graphView);
                    saveUtility.SaveGraphToExistingContainer(container);
                    EditorUtility.SetDirty(container);
                }
            }
        }

        public static void NotifyGraphChanged(DialogueGraph window)
        {
            if (window == null) return;
            _windowChangeTimes[window] = EditorApplication.timeSinceStartup;
            if (!_windowTimedBackupStartTimes.ContainsKey(window))
            {
                _windowTimedBackupStartTimes[window] = EditorApplication.timeSinceStartup;
            }
        }

        private static void PerformAutoSave(bool isForced, DialogueSettingsData settings)
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || _isAutoSaving) return;
            var windows = FindOpenDialogueGraphs();
            if (windows.Count == 0)
            {
                _lastAutoSaveTime = EditorApplication.timeSinceStartup;
                return;
            }

            _isAutoSaving = true;
            int savedCount = 0;
            try
            {
                foreach (var window in windows)
                {
                    if (window == null || window.graphView == null) continue;
                    bool hasChanges = window.HasUnsavedChanges();
                    if (!hasChanges && !isForced) continue;

                    if (AutoSaveSingleWindow(window, settings))
                    {
                        savedCount++;
                    }
                }

                if (savedCount > 0)
                {
                    bool isStableState = !EditorApplication.isCompiling &&
                                         !EditorApplication.isUpdating &&
                                         !EditorApplication.isPlaying &&
                                         !EditorApplication.isPaused;

                    if (isStableState)
                    {
                        AssetDatabase.SaveAssets();
                    }

                    _lastAutoSaveTime = EditorApplication.timeSinceStartup;
                    UpdateSessionActiveMarker(settings);

                    if (settings.General.ShowAutoSaveNotification)
                    {
                        Debug.Log($"AutoSave: Saved {savedCount} dialogue graph(s).");
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"AutoSave: Critical error during batch save: {e.Message}");
            }
            finally
            {
                _isAutoSaving = false;
            }
        }

        public static bool TrySaveOnWindowClose(DialogueGraph window)
        {
            if (window == null) return true;
            if (EditorApplication.isCompiling) return true;

            var settings = LoadSettings();
            if (settings == null) return false;
            if (!settings.General.AutoSaveOnUnityClose && !settings.General.AutoSaveOnGraphChange) return false;
            if (!window.HasUnsavedChanges()) return true;

            try
            {
                bool success = AutoSaveSingleWindow(window, settings);
                if (success)
                {
                    CUL.Log($"AutoSave: Saved '{window.titleContent.text}' on window close.");
                    return true;
                }
            }
            catch (Exception e)
            {
                CUL.LogError($"AutoSave: Failed to save on window close: {e.Message}");
            }

            return false;
        }

        private static bool AutoSaveSingleWindow(DialogueGraph window, DialogueSettingsData settings, bool forceBackup = false)
        {
            if (window == null || window.graphView == null) return false;

            try
            {
                var container = window.GetCurrentLoadedContainer();
                if (container == null) return false;

                string targetPath = AssetDatabase.GetAssetPath(container);
                if (string.IsNullOrEmpty(targetPath) || !File.Exists(targetPath))
                {
                    return false;
                }

                bool isEmptyGraph = window.graphView.nodes.Cast<UnityEngine.UIElements.VisualElement>()
                    .OfType<BaseNode>()
                    .Count(n => !n.EntryPoint) == 0;

                if (isEmptyGraph) return false;

                bool shouldBackup = forceBackup || settings.General.EnableBackupBeforeOverwrite;

                if (shouldBackup)
                {
                    CreateVersionedBackup(targetPath, settings.General.AutoSaveMaxBackupCount);
                }

                var saveUtility = GraphSaveUtility.GetInstance(window.graphView);
                saveUtility.SaveGraphToExistingContainer(container);

                if (shouldBackup)
                {
                    CleanupOldBackups(targetPath, settings.General.AutoSaveMaxBackupCount);
                }

                return true;
            }
            catch (Exception e)
            {
                CUL.LogError($"AutoSave: Failed to save window '{window.titleContent.text}'. Error: {e.Message}");
                return false;
            }
        }

        public static void CreateVersionedBackup(string targetPath, int maxCount)
        {
            if (maxCount <= 0 || string.IsNullOrEmpty(targetPath) || !File.Exists(targetPath)) return;

            string originalDir = Path.GetDirectoryName(targetPath);
            string backupDir = Path.Combine(originalDir, BackupSubfolderName);

            if (!Directory.Exists(backupDir))
            {
                try { Directory.CreateDirectory(backupDir); }
                catch (Exception ex) { CUL.LogError($"[AutoSave] Failed to create backup directory {backupDir}: {ex.Message}"); return; }
            }

            string baseName = Path.GetFileNameWithoutExtension(targetPath);

            var backupFiles = Directory.Exists(backupDir)
                ? Directory.GetFiles(backupDir, $"{baseName}.backup*")
                    .Where(f => Regex.IsMatch(Path.GetFileName(f), BackupFilePattern))
                    .ToList()
                : new List<string>();

            try
            {
                if (backupFiles.Count < maxCount)
                {
                    var existingIndices = new HashSet<int>();
                    foreach (var file in backupFiles)
                    {
                        string fileName = Path.GetFileName(file);
                        string numberStr = fileName.Substring(fileName.LastIndexOf(".backup") + 7);
                        if (int.TryParse(numberStr, out int idx))
                        {
                            existingIndices.Add(idx);
                        }
                    }

                    int nextIndex = 1;
                    while (existingIndices.Contains(nextIndex) && nextIndex <= maxCount)
                    {
                        nextIndex++;
                    }

                    if (nextIndex <= maxCount)
                    {
                        string newBackupPath = Path.Combine(backupDir, $"{baseName}.backup{nextIndex}");
                        File.Copy(targetPath, newBackupPath, overwrite: true);
                        CUL.Success($"[AutoSave] Created new backup: {newBackupPath}");
                    }
                }
                else
                {
                    string oldestFile = backupFiles
                        .OrderBy(f => File.GetLastWriteTime(f))
                        .FirstOrDefault();

                    if (oldestFile != null)
                    {
                        File.Copy(targetPath, oldestFile, overwrite: true);
                        CUL.Success($"[AutoSave] Overwrote oldest backup (ring buffer): {oldestFile}");
                    }
                }
            }
            catch (Exception ex)
            {
                CUL.LogError($"[AutoSave] Failed to create versioned backup for {targetPath}: {ex.Message}");
            }
        }

        private static void CleanupOldBackups(string mainFilePath, int maxCount)
        {
            if (maxCount <= 0) return;

            string originalDir = Path.GetDirectoryName(mainFilePath);
            string backupDir = Path.Combine(originalDir, BackupSubfolderName);

            if (!Directory.Exists(backupDir)) return;

            string baseName = Path.GetFileNameWithoutExtension(mainFilePath);
            var backupFiles = Directory.GetFiles(backupDir, $"{baseName}.backup*")
                .Where(f => Regex.IsMatch(Path.GetFileName(f), BackupFilePattern))
                .ToList();

            while (backupFiles.Count > maxCount)
            {
                string oldestFile = backupFiles
                    .OrderBy(f => File.GetLastWriteTime(f))
                    .FirstOrDefault();

                if (oldestFile != null)
                {
                    try
                    {
                        File.Delete(oldestFile);
                        backupFiles.Remove(oldestFile);
                    }
                    catch (Exception ex)
                    {
                        CUL.LogWarning($"[AutoSave] Failed to delete old backup {oldestFile}: {ex.Message}");
                        break;
                    }
                }
                else
                {
                    break;
                }
            }
        }

        private static string GetAutoSavePathForWindow(DialogueGraph window, DialogueSettingsData settings)
        {
            if (_windowAutoSavePaths.TryGetValue(window, out string existingPath))
                return existingPath;

            string folderPath = GetAutoSaveFolderPath(settings);
            if (string.IsNullOrEmpty(folderPath)) return null;

            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string fileName = $"{AutoSaveFilePrefix}{timestamp}_w{window.GetEntityId()}.asset";
            return Path.Combine(folderPath, fileName).Replace("\\", "/");
        }

        private static string GetAutoSaveFolderPath(DialogueSettingsData settings)
        {
            string path = settings.General.autoSaveFolderPath;
            if (settings.General.enableAutoSaveLocation && !string.IsNullOrEmpty(path))
            {
                string fullPath = settings.GetFullPath(path);
                if (Directory.Exists(fullPath)) return fullPath;
            }

            string fallback = Path.Combine(Application.dataPath, "DialogueSystem/AutoSaves");
            if (!Directory.Exists(fallback))
            {
                try { Directory.CreateDirectory(fallback); } catch { return null; }
            }
            return fallback;
        }

        private static void UpdateSessionActiveMarker(DialogueSettingsData settings)
        {
            string folder = GetAutoSaveFolderPath(settings);
            if (string.IsNullOrEmpty(folder)) return;

            string markerPath = Path.Combine(folder, MarkerSessionActive);
            var json = JsonUtility.ToJson(new SessionMarkerData { lastAutoSaveTime = DateTime.Now.ToString("o") });
            File.WriteAllText(markerPath, json);
        }

        private static void CreateSessionCompleteMarker(DialogueSettingsData settings)
        {
            string folder = GetAutoSaveFolderPath(settings);
            if (string.IsNullOrEmpty(folder)) return;

            File.WriteAllText(Path.Combine(folder, MarkerSessionComplete), "Complete");
            string activePath = Path.Combine(folder, MarkerSessionActive);
            if (File.Exists(activePath)) File.Delete(activePath);
        }

        private static void CheckAndOfferRecovery()
        {
            var settings = LoadSettings();
            if (settings == null) return;

            string folder = GetAutoSaveFolderPath(settings);
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return;

            string completeMarker = Path.Combine(folder, MarkerSessionComplete);
            string activeMarker = Path.Combine(folder, MarkerSessionActive);
            bool wasCrash = !File.Exists(completeMarker);
            bool hasAutoSaves = Directory.GetFiles(folder, $"{AutoSaveFilePrefix}*.asset").Length > 0;

            if (wasCrash && hasAutoSaves)
            {
                int option = EditorUtility.DisplayDialogComplex(
                    "Восстановление после сбоя",
                    "Обнаружены несохраненные изменения (автосохранение).\nВосстановить последние данные?",
                    "Восстановить",
                    "Удалить всё",
                    "Отмена"
                );

                string[] autoSaveFiles = Directory.GetFiles(folder, $"{AutoSaveFilePrefix}*.asset");

                if (option == 0)
                {
                    string latestFile = autoSaveFiles
                        .OrderByDescending(f => new FileInfo(f).CreationTime)
                        .FirstOrDefault();

                    if (!string.IsNullOrEmpty(latestFile))
                    {
                        string recoveredName = "Recovered_" + Path.GetFileName(latestFile);
                        string recoveredPath = Path.Combine(folder, recoveredName);
                        File.Copy(latestFile, recoveredPath, overwrite: true);

                        var container = AssetDatabase.LoadAssetAtPath<DialogueContainer>(recoveredPath);
                        if (container != null)
                        {
                            var win = Resources.FindObjectsOfTypeAll<DialogueGraph>().FirstOrDefault(w => w != null && w.rootVisualElement != null);
                            if (win != null)
                            {
                                var field = win.rootVisualElement.Q<ObjectField>("Dialogue File");
                                if (field != null) field.value = container;

                                var loadMethod = win.GetType().GetMethod(
                                    "LoadDialogueFromFile",
                                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance
                                );
                                loadMethod?.Invoke(win, new object[] { container });
                                Debug.Log("Auto-save recovery: dialogue restored successfully in open editor window.");
                            }
                            else
                            {
                                Debug.LogWarning("Auto-save recovery: DialogueGraph window is closed. Recovery deferred until window open.");
                            }
                        }
                        Debug.LogWarning("Auto-save recovery: restored dialogue from crash session.");
                    }
                }
                else if (option == 1)
                {
                    foreach (var f in autoSaveFiles) File.Delete(f);
                    Debug.Log("Auto-save: user declined recovery, files deleted.");
                }

                if (File.Exists(activeMarker)) File.Delete(activeMarker);
                if (File.Exists(completeMarker)) File.Delete(completeMarker);
            }
            else if (File.Exists(completeMarker))
            {
                if (hasAutoSaves)
                {
                    foreach (var f in Directory.GetFiles(folder, $"{AutoSaveFilePrefix}*.asset")) File.Delete(f);
                }
                File.Delete(completeMarker);
                if (File.Exists(activeMarker)) File.Delete(activeMarker);
            }
        }

        private static List<DialogueGraph> FindOpenDialogueGraphs()
        {
            return Resources.FindObjectsOfTypeAll<DialogueGraph>()
                .Where(w => w != null && w.graphView != null)
                .ToList();
        }

        private static DialogueSettingsData LoadSettings()
        {
            string[] guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
            if (guids.Length > 0)
                return AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(AssetDatabase.GUIDToAssetPath(guids[0]));
            return null;
        }

        [Serializable]
        private class SessionMarkerData
        {
            public string lastAutoSaveTime;
        }
    }
}
#endif