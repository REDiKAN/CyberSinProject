using UnityEngine;
using System.IO;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Глобальные настройки системы диалогов.
/// Использует правильный порядок инициализации с ожиданием ProjectAssetCache.
/// </summary>
public class DialogueGlobalSettings : MonoBehaviour
{
    [HideInInspector] public bool RequireButtonPress = false;
    private string _settingsFilePath;

    private static DialogueGlobalSettings _instance;
    private static bool _isShuttingDown = false;
    private static bool _isInitializating = false;

    public static DialogueGlobalSettings Instance
    {
        get
        {
            if (_isShuttingDown) return null;
            
            if (_instance == null && !_isInitializating)
            {
                var go = new GameObject("[DialogueGlobalSettings]");
                _instance = go.AddComponent<DialogueGlobalSettings>();
                DontDestroyOnLoad(go);
                go.hideFlags = HideFlags.HideAndDontSave;
                _isInitializating = true;
            }
            return _instance;
        }
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        _isInitializating = false; // Сбрасываем флаг, так как инициализация завершена
        DontDestroyOnLoad(gameObject);
        gameObject.hideFlags = HideFlags.HideAndDontSave;
        
        // Не пытаемся инициализировать ProjectAssetCache здесь - это вызывает проблемы порядка инициализации
        // Настройки будут загружены когда они понадобятся
        LoadSettings();
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            _instance = null;
            _isInitializating = false;
        }
    }

    private void OnApplicationQuit()
    {
        _isShuttingDown = true;
    }

    public void SetSettingsFilePath(string path)
    {
        _settingsFilePath = path;
        LoadSettings();
    }

    public void LoadSettings()
    {
        if (string.IsNullOrEmpty(_settingsFilePath))
            _settingsFilePath = Path.Combine(Application.persistentDataPath, "dialogue_settings.json");

        bool loaded = false;

        #if UNITY_EDITOR

        string[] guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            var settingsData = AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(path);
            if (settingsData != null)
            {
                RequireButtonPress = settingsData.Testing.RequireButtonPress;
                Debug.Log($"[DialogueGlobalSettings] Loaded from SO (Editor): {RequireButtonPress}");
                loaded = true;
            }
        }

        #endif

        if (!loaded)
        {
            var runtimeSettings = Resources.Load<DialogueSettingsData>("DialogueSettings");
            if (runtimeSettings != null)
            {
                RequireButtonPress = runtimeSettings.Testing.RequireButtonPress;
                Debug.Log($"[DialogueGlobalSettings] Loaded from Resources: {RequireButtonPress}");
                loaded = true;
            }
        }

        if (!loaded && File.Exists(_settingsFilePath))
        {
            try
            {
                string json = File.ReadAllText(_settingsFilePath);
                var data = JsonUtility.FromJson<DialogueSettingsJson>(json);
                RequireButtonPress = data.RequireButtonPress;
                Debug.Log($"[DialogueGlobalSettings] Loaded from JSON: {RequireButtonPress}");
                loaded = true;
            }
            catch (System.Exception e)
                { Debug.LogWarning($"[DialogueGlobalSettings] JSON parse failed: {e.Message}"); }
        }

        if (!loaded)
        {
            RequireButtonPress = false;
            Debug.LogWarning("[DialogueGlobalSettings] Settings not found. Using default RequireButtonPress = false.");
        }
    }

    public void SaveSettings()
    {
        var data = new DialogueSettingsJson { RequireButtonPress = RequireButtonPress };
        try
        {
            string json = JsonUtility.ToJson(data, prettyPrint: true);
            File.WriteAllText(_settingsFilePath, json);
            Debug.Log($"[DialogueGlobalSettings] Saved to: {_settingsFilePath}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[DialogueGlobalSettings] Save failed: {e.Message}");
        }
    }

    public void SetRequireButtonPress(bool value) => RequireButtonPress = value;

    [System.Serializable]
    private class DialogueSettingsJson { public bool RequireButtonPress; }
}