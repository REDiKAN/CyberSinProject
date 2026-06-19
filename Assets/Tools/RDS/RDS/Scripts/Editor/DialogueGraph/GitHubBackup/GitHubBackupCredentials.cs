#if UNITY_EDITOR
using UnityEditor;

namespace DialogueSystem.Editor.GitHubBackup
{
    public static class GitHubBackupCredentials
    {
        private const string PAT_KEY = "DialogueBackup.GitHub.PAT";

        public static string GetPAT()
        {
            return EditorPrefs.GetString(PAT_KEY, "");
        }

        public static void SetPAT(string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                EditorPrefs.DeleteKey(PAT_KEY);
            }
            else
            {
                EditorPrefs.SetString(PAT_KEY, token);
            }
        }

        public static bool HasPAT()
        {
            return !string.IsNullOrEmpty(EditorPrefs.GetString(PAT_KEY, ""));
        }
    }
}
#endif