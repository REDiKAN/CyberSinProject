#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using System.IO;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "DialogueSettings", menuName = "Dialogue System/Settings Data")]
public class DialogueSettingsData : ScriptableObject
{
    public bool EnableTimedBackup = true;
    [Range(60f, 3600f)]
    public float TimedBackupIntervalSeconds = 300f;
    public bool EnableHotkeyUndoRedo = false;
    public GeneralSettings General = new GeneralSettings();
    public UISettings UI = new UISettings();
    public StatisticsSettings Statistics = new StatisticsSettings();
    public GitHubBackupSettings GitHubBackup = new GitHubBackupSettings();
    [SerializeField] private List<string> _favoriteNodeTypes = new List<string>();
    public TestingSettings Testing = new TestingSettings();

    [Header("Keyboard Navigation")]
    [Tooltip("Включает клавиатурное перемещение камеры графа (стрелки / запятая, точка).")]
    public bool EnableKeyboardNavigation = true;
    [Tooltip("Базовый шаг панорамирования в пикселях при зуме 1.0x. Реальный шаг масштабируется обратно зуму.")]
    [Range(10f, 200f)]
    public float KeyboardPanStep = 50f;
    [Tooltip("Интервал обновления при удержании клавиши (сек). Меньше = плавнее, но выше нагрузка на UI Toolkit.")]
    [Range(0.005f, 0.05f)]
    public float KeyboardPanRepeatInterval = 0.015f;

    [System.Serializable]
    public class TestingSettings
    {
        [Tooltip("Глобальное значение Require Button Press для тестирования в Editor. В runtime это значение берётся из JSON-файла настроек игры (DialogueGlobalSettings).")]
        public bool RequireButtonPress = false;
    }

    [Tooltip("Закрывать редактор текста при клике по фону")]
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
        [Tooltip("Интервал автоматического автосохранения в секундах.")]
        public float AutoSaveIntervalSeconds = 120f;
        [Tooltip("Включает автоматическое сохранение при изменении графа.")]
        public bool AutoSaveOnGraphChange = true;
        [Tooltip("Время задержки перед сохранением после последнего изменения.")]
        public float AutoSaveDebounceSeconds = 5f;
        [Tooltip("Автоматическое сохранение при входе в Play Mode.")]
        public bool AutoSaveOnPlayMode = true;
        [Tooltip("Автоматическое сохранение при компиляции скриптов.")]
        public bool AutoSaveOnDomainReload = true;
        [Tooltip("Максимальное количество хранимых версий бэкапов.")]
        public int AutoSaveMaxBackupCount = 10;
        [Tooltip("Показывать уведомление после успешного автосохранения.")]
        public bool ShowAutoSaveNotification = true;
        [Tooltip("Создавать backup-файл перед перезаписью основного файла.")]
        public bool EnableBackupBeforeOverwrite = true;
        [Tooltip("Включает независимый таймер резервного копирования.")]
        public bool EnableTimedBackup = true;
        [Tooltip("Интервал таймера резервного копирования в секундах.")]
        [Range(60f, 3600f)]
        public float TimedBackupIntervalSeconds = 300f;
    }

    [System.Serializable]
    public class UISettings
    {
        public bool UseCustomBackgroundColor = false;
        public Color CustomBackgroundColor = new Color(0.15f, 0.15f, 0.15f, 1f);
        [Range(8, 24)]
        public int EditorTextFontSize = 14;
        public bool LimitSpeechNodeWidth = true;
        [Tooltip("Включить возможность масштабирования графа. Если false, кнопки зума будут отключены.")]
        public bool EnableZoom = true;
        [Tooltip("Закрывать редактор текста при клике по фону")]
        public bool CloseTextEditorOnBackgroundClick = true;
        [Tooltip("True: TextEditor открывается в независимом окне (EditorWindow). False: TextEditor внутри графа (модалка).")]
        public bool EnableFloatingTextEditor = false;
        [Tooltip("Минимальный масштаб графа (отдаление). Значение < 0.05f может вызвать NaN в UI Toolkit.")]
        [Range(0.05f, 1.0f)]
        public float MinZoomScale = 0.1f;
        [Tooltip("Максимальный масштаб графа (приближение). Значение > 10.0f может вызвать проблемы производительности.")]
        [Range(1.0f, 15.0f)]
        public float MaxZoomScale = 4.0f;
        [Tooltip("Включить оптимизацию UI: скрывать текстовые превью при сильном отдалении графа для улучшения FPS Editor при 500+ узлах.")]
        public bool EnableTextLOD = true;
        [Tooltip("Порог, при котором текст скрывается. Рекомендуемое значение: 0.30")]
        [Range(0.05f, 0.50f)]
        public float TextLODHideThreshold = 0.30f;
        [Tooltip("Порог, при котором текст возвращается (гистерезис). Должен быть > HideThreshold.")]
        [Range(0.35f, 0.80f)]
        public float TextLODShowThreshold = 0.45f;
        [Header("Keyboard Navigation")]
        [Tooltip("Включает клавиатурное перемещение камеры графа (стрелки / запятая, точка).")]
        public bool EnableKeyboardNavigation = true;
        [Tooltip("Базовый шаг панорамирования в пикселях при зуме 1.0x. Реальный шаг масштабируется обратно зуму.")]
        [Range(10f, 200f)]
        public float KeyboardPanStep = 50f;
        [Tooltip("Интервал обновления при удержании клавиши (сек). Меньше = плавнее, но выше нагрузка на UI Toolkit.")]
        [Range(0.005f, 0.05f)]
        public float KeyboardPanRepeatInterval = 0.015f;
    }

    [System.Serializable]
    public class StatisticsSettings
    {
        [Range(50, 500)] public int ReadingSpeedWordsPerMinute = 200;
    }

    [System.Serializable]
    public class GitHubBackupSettings
    {
        [Tooltip("Включить автоматическую отправку бэкапов в GitHub.")]
        public bool EnableGitHubSync = false;

        [Tooltip("URL репозитория (HTTPS). Пример: https://github.com/owner/repo.git")]
        public string RepositoryUrl = "";

        [Tooltip("Имя ветки для бэкапов. По умолчанию dialogue-backups.")]
        public string BackupBranchName = "dialogue-backups";

        [Tooltip("Имя автора коммитов.")]
        public string CommitAuthorName = "Dialogue Backup Bot";

        [Tooltip("Email автора коммитов.")]
        public string CommitAuthorEmail = "dialogue-backup-bot@local";

        [Tooltip("Скрывать успешные пуши из лога (только ошибки).")]
        public bool SilentOnSuccess = false;
    }
}