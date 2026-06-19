#if UNITY_EDITOR
using System;
using System.Collections.Generic;

namespace DialogueSystem.Editor.GitHubBackup
{
    [Serializable]
    public class SyncStateData
    {
        public int version = 1;
        public List<SyncStateEntry> entries = new List<SyncStateEntry>();
    }
}
#endif