#if UNITY_EDITOR
using System;
using System.IO;
using System.Threading.Tasks;
using CustomLogger;
using UnityEditor;
using UnityEngine;

namespace DialogueSystem.Editor.GitHubBackup
{
    public class GitHubBackupRepoManager
    {
        private const string LOG_PREFIX = "[GitHubBackup]";
        private readonly string _repoPath;
        private readonly string _branchName;
        private readonly GitHubBackupGitClient _gitClient;
        private bool _isInitialized;

        public string RepoPath => _repoPath;
        public bool IsInitialized => _isInitialized;

        public GitHubBackupRepoManager(string branchName)
        {
            _branchName = branchName;
            _repoPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "DialogueBackupGitHub", "backups-repo"));
            _gitClient = new GitHubBackupGitClient();
        }

        public async Task<bool> InitializeAsync(string remoteUrl, string pat)
        {
            if (_isInitialized)
                return true;

            try
            {
                if (!Directory.Exists(_repoPath))
                {
                    Directory.CreateDirectory(_repoPath);
                    CUL.Log($"{LOG_PREFIX} Created backup repo directory");
                }

                var gitDir = Path.Combine(_repoPath, ".git");
                if (!Directory.Exists(gitDir))
                {
                    var (initSuccess, _, initError) = await _gitClient.ExecuteGitCommandAsync(
                        _repoPath,
                        "-c credential.helper= -c core.askpass= init"
                    );

                    if (!initSuccess)
                    {
                        CUL.LogError($"{LOG_PREFIX} Failed to init repo: {initError}");
                        return false;
                    }

                    await _gitClient.ExecuteGitCommandAsync(
                        _repoPath,
                        $"-c credential.helper= -c core.askpass= checkout -b {_branchName}"
                    );

                    var authenticatedUrl = _gitClient.InjectPAT(remoteUrl, pat);
                    await _gitClient.ExecuteGitCommandAsync(
                        _repoPath,
                        $"-c credential.helper= -c core.askpass= remote add origin {authenticatedUrl}"
                    );

                    CUL.Log($"{LOG_PREFIX} Backup repo initialized");
                }

                var (branchSuccess, branchOutput, _) = await _gitClient.ExecuteGitCommandAsync(
                    _repoPath,
                    "-c credential.helper= -c core.askpass= branch --show-current"
                );

                if (branchSuccess && !string.IsNullOrEmpty(branchOutput) && branchOutput.Trim() != _branchName)
                {
                    await _gitClient.ExecuteGitCommandAsync(
                        _repoPath,
                        $"-c credential.helper= -c core.askpass= checkout {_branchName}"
                    );
                }

                _isInitialized = true;
                return true;
            }
            catch (Exception ex)
            {
                CUL.LogError($"{LOG_PREFIX} Exception during repo initialization: {ex.Message}");
                return false;
            }
        }

        public string GetRepoFilePath(string relativePath)
        {
            return Path.Combine(_repoPath, relativePath);
        }

        public void EnsureDirectoryExists(string filePath)
        {
            var directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }
        }

        public string GetRelativePathInRepo(string absoluteFilePath)
        {
            var projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var relativePath = Path.GetRelativePath(projectRoot, absoluteFilePath);
            return relativePath.Replace("\\", "/");
        }
    }
}
#endif