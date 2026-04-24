using UnityEngine;
using System.IO;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class DialogueGlobalSettings : MonoBehaviour
{
    [HideInInspector] public bool RequireButtonPress = false;
    private string _settingsFilePath;

    private static DialogueGlobalSettings _instance;
    private static bool _isShuttingDown = false;

    // Очистка статики для корректной работы при перезапусках в редакторе
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        _instance = null;
        _isShuttingDown = false;
    }

    public static DialogueGlobalSettings Instance
    {
        get
        {
            if (_isShuttingDown) return null;
            
            if (_instance == null)
            {
                _instance = FindObjectOfType<DialogueGlobalSettings>();
                if (_instance == null && Application.isPlaying)
                {
                    var go = new GameObject("[DialogueGlobalSettings]");
                    _instance = go.AddComponent<DialogueGlobalSettings>();
                    DontDestroyOnLoad(go);
                }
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
        DontDestroyOnLoad(gameObject);
        
        // Скрываем из иерархии, если нужно, но для отладки лучше видеть
        // gameObject.hideFlags = HideFlags.HideAndDontSave;
        
        LoadSettings();
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    private void OnApplicationQuit() => _isShuttingDown = true;

    public void LoadSettings()
    {
        _settingsFilePath = Path.Combine(Application.persistentDataPath, "dialogue_settings.json");
        bool loaded = false;

        // 1. Попытка загрузить через ScriptableObject (наивысший приоритет)
        // В редакторе ищем через AssetDatabase, в билде через Resources
#if UNITY_EDITOR
        string[] guids = AssetDatabase.FindAssets("t:DialogueSettingsData");
        if (guids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            var settingsData = AssetDatabase.LoadAssetAtPath<DialogueSettingsData>(path);
            if (settingsData != null)
            {
                RequireButtonPress = settingsData.Testing.RequireButtonPress;
                Debug.Log($"[DialogueGlobalSettings] Загружено из ассета (Editor): {RequireButtonPress}");
                loaded = true;
            }
        }
#endif

        if (!loaded)
        {
            // Убедись, что файл настроек лежит в папке Resources и называется DialogueSettings
            var runtimeSettings = Resources.Load<DialogueSettingsData>("DialogueSettings");
            if (runtimeSettings != null)
            {
                RequireButtonPress = runtimeSettings.Testing.RequireButtonPress;
                Debug.Log($"[DialogueGlobalSettings] Загружено из Resources: {RequireButtonPress}");
                loaded = true;
            }
        }

        // 2. Попытка загрузить из JSON (перекрывает настройки если файл существует)
        if (File.Exists(_settingsFilePath))
        {
            try
            {
                string json = File.ReadAllText(_settingsFilePath);
                var data = JsonUtility.FromJson<DialogueSettingsJson>(json);
                RequireButtonPress = data.RequireButtonPress;
                Debug.Log($"[DialogueGlobalSettings] Перекрыто из JSON: {RequireButtonPress}");
                loaded = true;
            }
            catch { }
        }

        if (!loaded)
        {
            Debug.LogWarning("[DialogueGlobalSettings] Настройки не найдены. Использую значения по умолчанию.");
            RequireButtonPress = false;
        }
    }

    public void SetRequireButtonPress(bool value) => RequireButtonPress = value;

    [System.Serializable]
    private class DialogueSettingsJson { public bool RequireButtonPress; }
}