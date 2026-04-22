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
        [Tooltip("Глобальное значение Require Button Press для тестирования в Editor. " +
                 "В runtime это значение загружается из JSON-файла настроек игры.")]
        public bool RequireButtonPress = false;
    }

    [Tooltip("Закрывать окно редактирования текста при клике по пустому фону графа")]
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

        [Tooltip("Интервал периодического автосохранения в секундах. Минимум: 30.")]
        public float AutoSaveIntervalSeconds = 120f;

        [Tooltip("Автосохранять после изменений графа (с debounce-задержкой).")]
        public bool AutoSaveOnGraphChange = true;

        [Tooltip("Время ожидания (секунды) после последнего изменения перед автосохранением.")]
        public float AutoSaveDebounceSeconds = 5f;

        [Tooltip("Автосохранять перед переходом в Play Mode.")]
        public bool AutoSaveOnPlayMode = true;

        [Tooltip("Автосохранять перед перекомпиляцией скриптов (Domain Reload).")]
        public bool AutoSaveOnDomainReload = true;

        [Tooltip("Максимальное количество файлов автосохранения. Старые удаляются автоматически.")]
        public int AutoSaveMaxBackupCount = 10;

        [Tooltip("Показывать уведомление при выполнении автосохранения.")]
        public bool ShowAutoSaveNotification = true;

        [Tooltip("Создавать backup-копию (.backup) перед перезаписью существующего файла.")]
        public bool EnableBackupBeforeOverwrite = true;
    }

    [System.Serializable]
    public class UISettings
    {
        public bool UseCustomBackgroundColor = false;
        public Color CustomBackgroundColor = new Color(0.15f, 0.15f, 0.15f, 1f);

        [Range(8, 24)]
        public int EditorTextFontSize = 14;

        public bool LimitSpeechNodeWidth = true;

        [Tooltip("Включает или отключает возможность масштабирования графа (Zoom). Если false, колесо мыши будет игнорироваться.")]
        public bool EnableZoom = true;

        [Tooltip("Закрывает окно редактирования текста при клике по пустому фону графа")]
        public bool CloseTextEditorOnBackgroundClick = true;

        [Tooltip("True: TextEditor открывается в независимом плавающем окне (EditorWindow). False: TextEditor встроен в граф (панель).")]
        public bool EnableFloatingTextEditor = false;

        [Tooltip("Минимальный масштаб зума (отдаление). Значения < 0.05f могут вызвать NaN в UI Toolkit.")]
        [Range(0.05f, 1.0f)]
        public float MinZoomScale = 0.1f;

        [Tooltip("Максимальный масштаб зума (приближение). Значения > 10.0f могут вызвать переполнение буфера рендера.")]
        [Range(1.0f, 15.0f)]
        public float MaxZoomScale = 4.0f;

        [Tooltip("Включает оптимизацию UI: скрытие текстовых превью при отдалении графа для повышения FPS Editor при 500+ узлах.")]
        public bool EnableTextLOD = true;

        [Tooltip("Масштаб, при котором текст скрывается. Рекомендуемое значение: 0.30")]
        [Range(0.05f, 0.50f)]
        public float TextLODHideThreshold = 0.30f;

        [Tooltip("Масштаб, при котором текст возвращается обратно (гистерезис). Должен быть > HideThreshold.")]
        [Range(0.35f, 0.80f)]
        public float TextLODShowThreshold = 0.45f;
    }

    [System.Serializable]
    public class StatisticsSettings
    {
        [Range(50, 500)] public int ReadingSpeedWordsPerMinute = 200;
    }
}