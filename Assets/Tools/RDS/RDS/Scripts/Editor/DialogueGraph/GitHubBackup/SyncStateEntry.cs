#if UNITY_EDITOR
using System;

namespace DialogueSystem.Editor.GitHubBackup
{
    [Serializable]
    public class SyncStateEntry
    {
        public string filePath;
        public string fileHash;
        public long fileSize;
        public string createdAt;
        public string status;
        public string commitSha;
        public string lastAttempt;
        public int attempts;
        public string lastError;

        public SyncStateEntry()
        {
            status = "pending";
            attempts = 0;
        }
    }
}
#endif