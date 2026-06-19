#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using CustomLogger;
using UnityEditor;
using UnityEngine;

namespace DialogueSystem.Editor.GitHubBackup
{
    public class GitHubBackupQueue
    {
        private const string LOG_PREFIX = "[GitHubBackup]";
        private const string STATE_FILE = "sync_state.json";
        private const string QUEUE_FOLDER = "queue";

        private readonly string _basePath;
        private readonly string _stateFilePath;
        private readonly string _queuePath;
        private SyncStateData _stateData;
        private readonly object _lockObject = new object();

        public event Action OnSyncStateChanged;

        public GitHubBackupQueue()
        {
            _basePath = Path.Combine(Application.dataPath, "..", "Library", "DialogueBackupGitHub");
            _stateFilePath = Path.Combine(_basePath, STATE_FILE);
            _queuePath = Path.Combine(_basePath, QUEUE_FOLDER);

            EnsureDirectoriesExist();
            LoadState();
        }

        private void EnsureDirectoriesExist()
        {
            if (!Directory.Exists(_basePath))
                Directory.CreateDirectory(_basePath);

            if (!Directory.Exists(_queuePath))
                Directory.CreateDirectory(_queuePath);
        }

        public void LoadState()
        {
            lock (_lockObject)
            {
                try
                {
                    if (File.Exists(_stateFilePath))
                    {
                        var json = File.ReadAllText(_stateFilePath, Encoding.UTF8);
                        _stateData = JsonUtility.FromJson<SyncStateData>(json);
                    }
                    else
                    {
                        _stateData = new SyncStateData();
                    }
                }
                catch (Exception ex)
                {
                    CUL.LogError($"{LOG_PREFIX} Failed to load sync state: {ex.Message}");
                    _stateData = new SyncStateData();
                }
            }
        }

        public void SaveState()
        {
            lock (_lockObject)
            {
                try
                {
                    var json = JsonUtility.ToJson(_stateData, true);
                    File.WriteAllText(_stateFilePath, json, Encoding.UTF8);
                }
                catch (Exception ex)
                {
                    CUL.LogError($"{LOG_PREFIX} Failed to save sync state: {ex.Message}");
                }
            }
        }

        public string CalculateFileHash(string filePath)
        {
            try
            {
                using (var sha256 = SHA256.Create())
                using (var stream = File.OpenRead(filePath))
                {
                    var hash = sha256.ComputeHash(stream);
                    return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
                }
            }
            catch (Exception ex)
            {
                CUL.LogError($"{LOG_PREFIX} Failed to calculate hash for {filePath}: {ex.Message}");
                return null;
            }
        }

        public bool IsAlreadySynced(string filePath, string fileHash)
        {
            lock (_lockObject)
            {
                var entry = _stateData.entries.FirstOrDefault(e =>
                    e.filePath == filePath && e.fileHash == fileHash && e.status == "synced");
                return entry != null;
            }
        }

        public SyncStateEntry FindPendingEntry(string filePath, string fileHash)
        {
            lock (_lockObject)
            {
                return _stateData.entries.FirstOrDefault(e =>
                    e.filePath == filePath && e.fileHash == fileHash &&
                    (e.status == "pending" || e.status == "failed"));
            }
        }

        public string EnqueueBackup(string sourceFilePath, string relativePath)
        {
            try
            {
                var fileHash = CalculateFileHash(sourceFilePath);
                if (string.IsNullOrEmpty(fileHash))
                    return null;

                if (IsAlreadySynced(relativePath, fileHash))
                {
                    CUL.Log($"{LOG_PREFIX} Already synced: {Path.GetFileName(sourceFilePath)}");
                    return null;
                }

                var existingEntry = FindPendingEntry(relativePath, fileHash);
                if (existingEntry != null)
                {
                    CUL.Log($"{LOG_PREFIX} Already in queue: {Path.GetFileName(sourceFilePath)}");
                    return existingEntry.filePath;
                }

                var guid = Guid.NewGuid().ToString("N");
                var timestamp = DateTime.Now.ToString("yyyyMMddHHmmssfff");
                var queueFileName = $"{guid}_{timestamp}.backup";
                var queueFilePath = Path.Combine(_queuePath, queueFileName);

                File.Copy(sourceFilePath, queueFilePath, true);

                var entry = new SyncStateEntry
                {
                    filePath = relativePath,
                    fileHash = fileHash,
                    fileSize = new FileInfo(sourceFilePath).Length,
                    createdAt = DateTimeOffset.Now.ToString("o"),
                    status = "pending",
                    attempts = 0,
                    lastAttempt = DateTimeOffset.Now.ToString("o")
                };

                lock (_lockObject)
                {
                    _stateData.entries.Add(entry);
                    SaveState();
                }

                OnSyncStateChanged?.Invoke();
                CUL.Log($"{LOG_PREFIX} Enqueued backup: {Path.GetFileName(sourceFilePath)}");
                return queueFilePath;
            }
            catch (Exception ex)
            {
                CUL.LogError($"{LOG_PREFIX} Failed to enqueue backup: {ex.Message}");
                return null;
            }
        }

        public void MarkAsSynced(string filePath, string commitSha)
        {
            lock (_lockObject)
            {
                var entry = _stateData.entries.FirstOrDefault(e => e.filePath == filePath && e.status != "synced");
                if (entry != null)
                {
                    entry.status = "synced";
                    entry.commitSha = commitSha;
                    entry.lastAttempt = DateTimeOffset.Now.ToString("o");
                    SaveState();
                    OnSyncStateChanged?.Invoke();
                }
            }
        }

        public void MarkAsFailed(string filePath, string error)
        {
            lock (_lockObject)
            {
                var entry = _stateData.entries.FirstOrDefault(e => e.filePath == filePath && e.status == "pending");
                if (entry != null)
                {
                    entry.status = "failed";
                    entry.lastAttempt = DateTimeOffset.Now.ToString("o");
                    entry.attempts++;
                    entry.lastError = error;
                    SaveState();
                    OnSyncStateChanged?.Invoke();
                }
            }
        }

        public List<SyncStateEntry> GetPendingEntries()
        {
            lock (_lockObject)
            {
                return _stateData.entries
                    .Where(e => e.status == "pending" || e.status == "failed")
                    .ToList();
            }
        }

        public string GetQueueFilePath(string relativePath)
        {
            lock (_lockObject)
            {
                var entry = _stateData.entries.FirstOrDefault(e =>
                    e.filePath == relativePath && (e.status == "pending" || e.status == "failed"));

                if (entry == null)
                    return null;

                var queueFiles = Directory.GetFiles(_queuePath, "*.backup");
                foreach (var file in queueFiles)
                {
                    var hash = CalculateFileHash(file);
                    if (hash == entry.fileHash)
                        return file;
                }

                return null;
            }
        }

        public void RemoveFromQueue(string queueFilePath)
        {
            try
            {
                if (File.Exists(queueFilePath))
                {
                    File.Delete(queueFilePath);
                }
            }
            catch (Exception ex)
            {
                CUL.LogWarning($"{LOG_PREFIX} Failed to remove queue file: {ex.Message}");
            }
        }

        public SyncStateEntry GetEntryStatus(string filePath)
        {
            lock (_lockObject)
            {
                return _stateData.entries.FirstOrDefault(e => e.filePath == filePath);
            }
        }

        public int GetPendingCount()
        {
            lock (_lockObject)
            {
                return _stateData.entries.Count(e => e.status == "pending" || e.status == "failed");
            }
        }
    }
}
#endif