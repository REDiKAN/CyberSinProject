#if UNITY_EDITOR
using System;
using System.IO;
using System.Threading.Tasks;
using CustomLogger;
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
        private static GitHubBackupWorktreeManager _worktreeManager;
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

            _worktreeManager = new GitHubBackupWorktreeManager(_cachedSettings.GitHubBackup.BackupBranchName);
            var initialized = await _worktreeManager.InitializeAsync();

            if (!initialized)
            {
                CUL.LogError($"{LOG_PREFIX} Failed to initialize worktree");
                return;
            }

            var pendingCount = _queue.GetPendingCount();
            if (pendingCount > 0 && !EditorPrefs.GetBool(POSTPONE_KEY, false))
            {
                var result = EditorUtility.DisplayDialogComplex(
                    "GitHub Backup Sync",
                    $"У вас {pendingCount} непушнутых бэкапов. Отправить сейчас?",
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

        public static void EnqueueBackup(string backupFilePath)
        {
            if (_cachedSettings == null)
                _cachedSettings = LoadSettings();

            if (_cachedSettings == null || !_cachedSettings.GitHubBackup.EnableGitHubSync)
                return;

            if (_worktreeManager == null)
                _worktreeManager = new GitHubBackupWorktreeManager(_cachedSettings.GitHubBackup.BackupBranchName);

            var relativePath = _worktreeManager.GetRelativePathInRepo(backupFilePath);
            var queueFilePath = _queue.EnqueueBackup(backupFilePath, relativePath);

            if (queueFilePath != null) { var _ = ProcessQueueAsync(); }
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

                if (_worktreeManager == null || !_worktreeManager.IsInitialized)
                {
                    _worktreeManager = new GitHubBackupWorktreeManager(_cachedSettings.GitHubBackup.BackupBranchName);
                    var initialized = await _worktreeManager.InitializeAsync();
                    if (!initialized)
                        return;
                }

                var pendingEntries = _queue.GetPendingEntries();
                var pat = GitHubBackupCredentials.GetPAT();
                var repoUrl = _cachedSettings.GitHubBackup.RepositoryUrl;

                foreach (var entry in pendingEntries)
                {
                    var queueFilePath = _queue.GetQueueFilePath(entry.filePath);
                    if (queueFilePath == null)
                    {
                        CUL.LogWarning($"{LOG_PREFIX} Queue file not found for: {entry.filePath}");
                        continue;
                    }

                    var worktreeFilePath = _worktreeManager.GetWorktreeFilePath(entry.filePath);
                    _worktreeManager.EnsureDirectoryExists(worktreeFilePath);

                    File.Copy(queueFilePath, worktreeFilePath, true);

                    var (addSuccess, _, addError) = await _gitClient.ExecuteGitCommandAsync(
                        _worktreeManager.WorktreePath,
                        $"add \"{entry.filePath}\"",
                        pat
                    );

                    if (!addSuccess)
                    {
                        _queue.MarkAsFailed(entry.filePath, addError);
                        continue;
                    }

                    var commitMessage = GenerateCommitMessage(entry.filePath, entry.createdAt);
                    var authorName = _cachedSettings.GitHubBackup.CommitAuthorName;
                    var authorEmail = _cachedSettings.GitHubBackup.CommitAuthorEmail;

                    var (commitSuccess, commitOutput, commitError) = await _gitClient.ExecuteGitCommandAsync(
                        _worktreeManager.WorktreePath,
                        $"commit -m \"{commitMessage}\" --author=\"{authorName} <{authorEmail}>\"",
                        pat
                    );

                    if (!commitSuccess)
                    {
                        _queue.MarkAsFailed(entry.filePath, commitError);
                        continue;
                    }

                    var commitSha = ExtractCommitSha(commitOutput);

                    var authenticatedUrl = _gitClient.InjectPAT(repoUrl, pat);
                    var (pushSuccess, _, pushError) = await _gitClient.ExecuteGitCommandAsync(
                        _worktreeManager.WorktreePath,
                        $"push {authenticatedUrl} {_cachedSettings.GitHubBackup.BackupBranchName}",
                        pat
                    );

                    if (pushSuccess)
                    {
                        _queue.MarkAsSynced(entry.filePath, commitSha);
                        _queue.RemoveFromQueue(queueFilePath);

                        if (!_cachedSettings.GitHubBackup.SilentOnSuccess)
                        {
                            CUL.Success($"{LOG_PREFIX} Successfully pushed: {Path.GetFileName(entry.filePath)}");
                        }
                    }
                    else
                    {
                        _queue.MarkAsFailed(entry.filePath, pushError);
                    }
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

        private static string GenerateCommitMessage(string filePath, string createdAt)
        {
            var fileName = Path.GetFileNameWithoutExtension(filePath);
            var timestamp = DateTimeOffset.Now.ToString("o");
            return $"[auto-backup] {fileName} — {timestamp}";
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

            return null;
        }

        public static void PushNow()
        {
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