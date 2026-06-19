#if UNITY_EDITOR
using System;
using System.IO;
using System.Threading.Tasks;
using CustomLogger;
using UnityEditor;
using UnityEngine;

namespace DialogueSystem.Editor.GitHubBackup
{
    public class GitHubBackupWorktreeManager
    {
        private const string LOG_PREFIX = "[GitHubBackup]";
        private readonly string _worktreePath;
        private readonly string _branchName;
        private readonly GitHubBackupGitClient _gitClient;
        private bool _isInitialized;

        public string WorktreePath => _worktreePath;
        public bool IsInitialized => _isInitialized;

        public GitHubBackupWorktreeManager(string branchName)
        {
            _branchName = branchName;
            _worktreePath = Path.Combine(Application.dataPath, "..", "Library", "DialogueBackupGitHub", "worktree");
            _gitClient = new GitHubBackupGitClient();
        }

        public async Task<bool> InitializeAsync()
        {
            if (_isInitialized)
                return true;

            try
            {
                var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

                if (Directory.Exists(_worktreePath))
                {
                    try { Directory.Delete(_worktreePath, true); } catch { }
                }

                var (success, output, error) = await _gitClient.ExecuteGitCommandAsync(
                    projectRoot,
                    $"worktree list"
                );

                if (success && output.Contains(_worktreePath))
                {
                    _isInitialized = true;
                    CUL.Log($"{LOG_PREFIX} Worktree already exists");
                    return true;
                }

                (success, output, error) = await _gitClient.ExecuteGitCommandAsync(
                    projectRoot,
                    $"worktree add -B {_branchName} \"{_worktreePath}\""
                );

                if (success)
                {
                    _isInitialized = true;
                    CUL.Log($"{LOG_PREFIX} Worktree initialized successfully");
                    return true;
                }

                CUL.LogError($"{LOG_PREFIX} Failed to initialize worktree: {error}");
                return false;
            }
            catch (Exception ex)
            {
                CUL.LogError($"{LOG_PREFIX} Exception during worktree initialization: {ex.Message}");
                return false;
            }
        }

        public string GetRelativePathInRepo(string absoluteFilePath)
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var relativePath = Path.GetRelativePath(projectRoot, absoluteFilePath);
            return relativePath.Replace("\\", "/");
        }

        public string GetWorktreeFilePath(string relativePath)
        {
            return Path.Combine(_worktreePath, relativePath);
        }

        public void EnsureDirectoryExists(string filePath)
        {
            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
        }
    }
}
#endif