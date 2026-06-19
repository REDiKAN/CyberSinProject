#if UNITY_EDITOR
using CustomLogger;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace DialogueSystem.Editor.GitHubBackup
{
    [InitializeOnLoad]
    public static class GitHubBackupSyncInitializer
    {
        private const string LOG_PREFIX = "[GitHubBackup]";
        private const string POSTPONE_KEY = "DialogueBackup.GitHub.PostponeRetry";
        private static GitHubBackupQueue _queue;
        private static GitHubBackupRepoManager _repoManager;
        private static GitHubBackupGitClient _gitClient;
        private static bool _isProcessing;
        private static DialogueSettingsData _cachedSettings;

        public static event Action OnSyncStateChanged;

        static GitHubBackupSyncInitializer()
        {
            EditorApplication.delayCall += Initialize;
        }

        private static async void Initialize()
        {
            _queue = new GitHubBackupQueue();
            _queue.OnSyncStateChanged += () => OnSyncStateChanged?.Invoke();
            _gitClient = new GitHubBackupGitClient();
            _cachedSettings = LoadSettings();

            if (_cachedSettings == null || !_cachedSettings.GitHubBackup.EnableGitHubSync)
                return;

            var pat = GitHubBackupCredentials.GetPAT();
            var repoUrl = _cachedSettings.GitHubBackup.RepositoryUrl;

            if (string.IsNullOrEmpty(repoUrl) || string.IsNullOrEmpty(pat))
                return;

            _repoManager = new GitHubBackupRepoManager(_cachedSettings.GitHubBackup.BackupBranchName);
            var initialized = await _repoManager.InitializeAsync(repoUrl, pat);

            if (!initialized)
            {
                CUL.LogError($"{LOG_PREFIX} Failed to initialize backup repo");
                return;
            }

            var pendingCount = _queue.GetPendingCount();
            if (pendingCount > 0 && !EditorPrefs.GetBool(POSTPONE_KEY, false))
            {
                var result = EditorUtility.DisplayDialogComplex(
                    "GitHub Backup Sync",
                    $"У вас {pendingCount} ожидающих бэкапов. Отправить сейчас?",
                    "Да",
                    "Нет",
                    "Позже"
                );

                if (result == 0)
                {
                    await ProcessQueueAsync();
                }
                else if (result == 2)
                {
                    EditorPrefs.SetBool(POSTPONE_KEY, true);
                }
            }
        }

        public static void EnqueueMultipleBackups(string[] backupFilePaths)
        {
            if (backupFilePaths == null || backupFilePaths.Length == 0)
                return;

            if (_cachedSettings == null)
                _cachedSettings = LoadSettings();

            if (_cachedSettings == null || !_cachedSettings.GitHubBackup.EnableGitHubSync)
                return;

            if (_repoManager == null)
                _repoManager = new GitHubBackupRepoManager(_cachedSettings.GitHubBackup.BackupBranchName);

            int enqueued = 0;
            foreach (var path in backupFilePaths)
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) continue;
                var relativePath = _repoManager.GetRelativePathInRepo(path);
                var result = _queue.EnqueueBackup(path, relativePath);
                if (result != null) enqueued++;
            }

            if (enqueued > 0)
            {
                CUL.Log($"{LOG_PREFIX} Batch enqueued {enqueued} backup(s)");
                var _ = ProcessQueueAsync();
            }
        }

        public static void EnqueueBackup(string backupFilePath)
        {
            if (_cachedSettings == null)
                _cachedSettings = LoadSettings();

            if (_cachedSettings == null || !_cachedSettings.GitHubBackup.EnableGitHubSync)
                return;

            if (_repoManager == null)
                _repoManager = new GitHubBackupRepoManager(_cachedSettings.GitHubBackup.BackupBranchName);

            var relativePath = _repoManager.GetRelativePathInRepo(backupFilePath);
            var queueFilePath = _queue.EnqueueBackup(backupFilePath, relativePath);

            if (queueFilePath != null)
            {
                var _ = ProcessQueueAsync();
            }
        }

        private static async Task ProcessQueueAsync()
        {
            if (_isProcessing)
                return;

            _isProcessing = true;

            try
            {
                if (_cachedSettings == null)
                    _cachedSettings = LoadSettings();

                if (_cachedSettings == null || !_cachedSettings.GitHubBackup.EnableGitHubSync)
                    return;

                if (!GitHubBackupCredentials.HasPAT())
                {
                    CUL.LogError($"{LOG_PREFIX} PAT not configured");
                    return;
                }

                var pat = GitHubBackupCredentials.GetPAT();
                var repoUrl = _cachedSettings.GitHubBackup.RepositoryUrl;

                if (_repoManager == null || !_repoManager.IsInitialized)
                {
                    _repoManager = new GitHubBackupRepoManager(_cachedSettings.GitHubBackup.BackupBranchName);
                    var initialized = await _repoManager.InitializeAsync(repoUrl, pat);
                    if (!initialized)
                        return;
                }

                var pendingEntries = _queue.GetPendingEntries();
                if (pendingEntries.Count == 0)
                    return;

                var copiedEntries = new List<SyncStateEntry>();

                foreach (var entry in pendingEntries)
                {
                    var queueFilePath = _queue.GetQueueFilePath(entry.filePath);
                    if (queueFilePath == null)
                    {
                        CUL.LogWarning($"{LOG_PREFIX} Queue file not found for: {entry.filePath}");
                        continue;
                    }

                    var repoFilePath = _repoManager.GetRepoFilePath(entry.filePath);
                    _repoManager.EnsureDirectoryExists(repoFilePath);
                    File.Copy(queueFilePath, repoFilePath, true);
                    copiedEntries.Add(entry);
                }

                if (copiedEntries.Count == 0)
                    return;

                var (addSuccess, _, addError) = await _gitClient.ExecuteGitCommandAsync(
                    _repoManager.RepoPath,
                    "-c credential.helper= -c core.askpass= add -A",
                    pat
                );

                if (!addSuccess)
                {
                    foreach (var entry in copiedEntries)
                        _queue.MarkAsFailed(entry.filePath, addError);
                    return;
                }

                var commitMessage = GenerateBatchCommitMessage(copiedEntries);
                var authorName = _cachedSettings.GitHubBackup.CommitAuthorName;
                var authorEmail = _cachedSettings.GitHubBackup.CommitAuthorEmail;

                var (commitSuccess, commitOutput, commitError) = await _gitClient.ExecuteGitCommandAsync(
                    _repoManager.RepoPath,
                    $"-c credential.helper= -c core.askpass= commit -m \"{commitMessage}\" --author=\"{authorName} <{authorEmail}>\"",
                    pat
                );

                if (!commitSuccess)
                {
                    if (commitError.Contains("nothing to commit") || commitError.Contains("working tree clean"))
                    {
                        foreach (var entry in copiedEntries)
                        {
                            _queue.MarkAsSynced(entry.filePath, "skipped");
                            var qfp = _queue.GetQueueFilePath(entry.filePath);
                            if (qfp != null) _queue.RemoveFromQueue(qfp);
                        }
                        return;
                    }
                    foreach (var entry in copiedEntries)
                        _queue.MarkAsFailed(entry.filePath, commitError);
                    return;
                }

                var commitSha = ExtractCommitSha(commitOutput);
                var authenticatedUrl = _gitClient.InjectPAT(repoUrl, pat);

                var (pushSuccess, _, pushError) = await _gitClient.ExecuteGitCommandAsync(
                    _repoManager.RepoPath,
                    $"-c credential.helper= -c core.askpass= push {authenticatedUrl} {_cachedSettings.GitHubBackup.BackupBranchName}",
                    pat
                );

                if (!pushSuccess && pushError.Contains("has no upstream"))
                {
                    (pushSuccess, _, pushError) = await _gitClient.ExecuteGitCommandAsync(
                        _repoManager.RepoPath,
                        $"-c credential.helper= -c core.askpass= push -u {authenticatedUrl} {_cachedSettings.GitHubBackup.BackupBranchName}",
                        pat
                    );
                }

                if (pushSuccess)
                {
                    foreach (var entry in copiedEntries)
                    {
                        _queue.MarkAsSynced(entry.filePath, commitSha);
                        var qfp = _queue.GetQueueFilePath(entry.filePath);
                        if (qfp != null) _queue.RemoveFromQueue(qfp);
                    }

                    if (!_cachedSettings.GitHubBackup.SilentOnSuccess)
                    {
                        CUL.Success($"{LOG_PREFIX} Batch pushed {copiedEntries.Count} backup(s) in commit {commitSha?.Substring(0, Math.Min(7, commitSha?.Length ?? 0))}");
                    }
                }
                else
                {
                    foreach (var entry in copiedEntries)
                        _queue.MarkAsFailed(entry.filePath, pushError);
                }
            }
            catch (Exception ex)
            {
                CUL.LogError($"{LOG_PREFIX} Exception during queue processing: {ex.Message}");
            }
            finally
            {
                _isProcessing = false;
            }
        }

        private static string GenerateBatchCommitMessage(List<SyncStateEntry> entries)
        {
            var timestamp = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss");
            if (entries.Count == 1)
            {
                var fileName = Path.GetFileNameWithoutExtension(entries[0].filePath);
                return $"[auto-backup] {fileName} at {timestamp}";
            }
            var fileNames = entries.Select(e => Path.GetFileNameWithoutExtension(e.filePath)).Take(5).ToList();
            var namesList = string.Join(", ", fileNames);
            if (entries.Count > 5) namesList += $" +{entries.Count - 5} more";
            return $"[auto-backup] Batch: {entries.Count} dialogue backups ({namesList}) at {timestamp}";
        }

        private static string GenerateCommitMessage(string filePath, string createdAt)
        {
            var fileName = Path.GetFileNameWithoutExtension(filePath);
            var timestamp = DateTimeOffset.Now.ToString("o");
            return $"[auto-backup] {fileName} at {timestamp}";
        }

        private static string ExtractCommitSha(string commitOutput)
        {
            if (string.IsNullOrEmpty(commitOutput))
                return null;

            var lines = commitOutput.Split('\n');
            foreach (var line in lines)
            {
                if (line.StartsWith("[") && line.Contains("]"))
                {
                    var shaStart = line.IndexOf(' ') + 1;
                    var shaEnd = line.IndexOf(' ', shaStart);
                    if (shaStart > 0 && shaEnd > shaStart)
                    {
                        return line.Substring(shaStart, shaEnd - shaStart);
                    }
                }
            }

            foreach (var line in lines)
            {
                if (line.Contains("master") || line.Contains("main") || line.Contains("dialogue-backups"))
                {
                    var parts = line.Split(' ');
                    foreach (var part in parts)
                    {
                        if (part.Length >= 7 && part.Length <= 40 && System.Text.RegularExpressions.Regex.IsMatch(part, "^[a-f0-9]+$"))
                        {
                            return part;
                        }
                    }
                }
            }

            return null;
        }

        public static void PushNow()
        {
            EditorPrefs.DeleteKey(POSTPONE_KEY);
            var _ = ProcessQueueAsync();
        }

        public static SyncStateEntry GetEntryStatus(string filePath)
        {
            return _queue?.GetEntryStatus(filePath);
        }

        private static DialogueSettingsData LoadSettings()
        {
            var guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
            if (guids.Length > 0)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(path);
            }
            return null;
        }
    }
}
#endif