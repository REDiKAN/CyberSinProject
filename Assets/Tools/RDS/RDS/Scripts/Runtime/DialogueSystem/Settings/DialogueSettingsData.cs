using UnityEngine;
using System.Collections.Generic;
using System.IO;

#if UNITY_EDITOR
    using UnityEditor;
#endif

[CreateAssetMenu(fileName = "DialogueSettings", menuName = "Dialogue System/Settings Data")]
public class DialogueSettingsData : ScriptableObject
{
    public bool EnableHotkeyUndoRedo = false;
    public GeneralSettings General = new GeneralSettings();
    public UISettings UI = new UISettings();
    public StatisticsSettings Statistics = new StatisticsSettings();

    [SerializeField] private List<string> _favoriteNodeTypes = new List<string>();

    public TestingSettings Testing = new TestingSettings();

    [System.Serializable]
    public class TestingSettings
    {
        [Tooltip("√лобальное значение Require Button Press дл€ тестировани€ в Editor. " +
                 "¬ runtime это значение загружаетс€ из JSON-файла настроек игры.")]
        public bool RequireButtonPress = false;
    }

    [Tooltip("«акрывать окно редактировани€ текста при клике по пустому фону графа")]
    public bool CloseTextEditorOnBackgroundClick = true;
    public List<string> FavoriteNodeTypes
    {
        get
        {
            if (_favoriteNodeTypes == null || _favoriteNodeTypes.Count == 0)
                _favoriteNodeTypes = new List<string> { "SpeechNodeText", "OptionNodeText", "IntConditionNode", "EndNode" };
            return _favoriteNodeTypes;
        }
        set { _favoriteNodeTypes = value; }
    }

    private void OnEnable()
    {
        if (_favoriteNodeTypes == null) _favoriteNodeTypes = new List<string>();
        if (_favoriteNodeTypes.Count == 0)
            _favoriteNodeTypes.AddRange(new List<string> { "SpeechNodeText", "OptionNodeText", "IntConditionNode", "EndNode" });

#if UNITY_EDITOR
        ValidateAutoSaveFolder();
#endif
    }

    public void ValidateAutoSaveFolder()
    {
#if UNITY_EDITOR
        if (General.enableAutoSaveLocation && !string.IsNullOrEmpty(General.autoSaveFolderPath))
        {
            if (!IsValidSavePath(General.autoSaveFolderPath))
            {
                General.enableAutoSaveLocation = false;
                Debug.LogWarning($"Auto-save folder is not accessible: {General.autoSaveFolderPath}");
                EditorUtility.SetDirty(this);
                AssetDatabase.SaveAssets();
            }
        }
#endif
    }

    public bool IsValidSavePath(string relativePath)
    {
        if (string.IsNullOrEmpty(relativePath)) return false;
        string fullPath = GetFullPath(relativePath);
        return !string.IsNullOrEmpty(fullPath) && Directory.Exists(fullPath);
    }

    public string GetFullPath(string relativePath = null)
    {
        if (relativePath == null) relativePath = General.autoSaveFolderPath;
        if (string.IsNullOrEmpty(relativePath)) return null;
        if (relativePath.Contains("..") || relativePath.StartsWith("/") || relativePath.StartsWith("\\")) return null;
        return Path.Combine(Application.dataPath, relativePath);
    }

    public void SetAutoSaveFolderPath(string fullPath)
    {
#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(fullPath) && fullPath.StartsWith(Application.dataPath))
        {
            string relativePath = fullPath.Substring(Application.dataPath.Length + 1).Replace("\\", "/");
            if (Directory.Exists(fullPath))
            {
                General.autoSaveFolderPath = relativePath;
                General.enableAutoSaveLocation = true;
                return;
            }
        }
#endif
        General.enableAutoSaveLocation = false;
        Debug.LogWarning("Invalid auto-save folder path.");
    }

    [System.Serializable]
    public class GeneralSettings
    {
        public string DefaultMessageDelay = "0.5";
        public bool AutoScrollEnabled = true;
        public bool EnableQuickNodeCreationOnDragDrop = true;
        public bool EnableHotkeyUndoRedo = true;
        public bool AutoSaveOnUnityClose = true;
        public bool enableAutoSaveLocation = true;
        public string autoSaveFolderPath = "";
        public bool EnableEntryNodeMovement = false;
        public bool EnableLogPrefix = true;
        public string CustomLogPrefix = "[DialogueSystem] ";
    }

    [System.Serializable]
    public class UISettings
    {
        public bool UseCustomBackgroundColor = false;
        public Color CustomBackgroundColor = new Color(0.15f, 0.15f, 0.15f, 1f);

        [Range(8, 24)]
        public int EditorTextFontSize = 14;

        public bool LimitSpeechNodeWidth = true;

        [Tooltip("«акрывать окно редактировани€ текста при клике по пустому фону графа")]
        public bool CloseTextEditorOnBackgroundClick = true;

        [Tooltip("True: TextEditor открываетс€ в независимом плавающем окне (EditorWindow).\nFalse: TextEditor встраиваетс€ в граф (поведение по умолчанию).")]
        public bool EnableFloatingTextEditor = false;
    }

    [System.Serializable]
    public class StatisticsSettings
    {
        [Range(50, 500)] public int ReadingSpeedWordsPerMinute = 200;
    }
}