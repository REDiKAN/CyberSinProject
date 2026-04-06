using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Контроллер экрана настроек.
/// Обрабатывает изменение ползунков громкости и закрытие экрана.
/// </summary>
public class SettingsController : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private Slider _masterVolumeSlider;
    [SerializeField] private Slider _musicVolumeSlider;
    [SerializeField] private Slider _sfxVolumeSlider;
    [SerializeField] private Slider _voiceVolumeSlider;
    [SerializeField] private Button _closeButton;

    [Header("Settings")]
    [Tooltip("Сохранять настройки в PlayerPrefs")]
    [SerializeField] private bool _saveToPlayerPrefs = true;

    private UIManager _uiManager;

    private const string MasterVolumeKey = "MasterVolume";
    private const string MusicVolumeKey = "MusicVolume";
    private const string SFXVolumeKey = "SFXVolume";
    private const string VoiceVolumeKey = "VoiceVolume";

    private void Awake()
    {
        _uiManager = FindFirstObjectByType<UIManager>();
    }

    private void OnEnable()
    {
        if (_uiManager == null)
        {
            _uiManager = FindFirstObjectByType<UIManager>();
        }

        InitializeUI();
        LoadSettings();
        RegisterCallbacks();
    }

    private void OnDisable()
    {
        UnregisterCallbacks();
    }

    private void InitializeUI()
    {
        var root = GetComponent<UIDocument>()?.rootVisualElement;
        if (root == null)
        {
            Debug.LogWarning("SettingsController: UIDocument не найден на этом объекте!");
            return;
        }

        _masterVolumeSlider = root.Q<Slider>("MasterVolumeSlider");
        _musicVolumeSlider = root.Q<Slider>("MusicVolumeSlider");
        _sfxVolumeSlider = root.Q<Slider>("SFXVolumeSlider");
        _voiceVolumeSlider = root.Q<Slider>("VoiceVolumeSlider");
        _closeButton = root.Q<Button>("CloseButton");
    }

    private void RegisterCallbacks()
    {
        if (_masterVolumeSlider != null)
            _masterVolumeSlider.RegisterValueChangedCallback(OnMasterVolumeChanged);

        if (_musicVolumeSlider != null)
            _musicVolumeSlider.RegisterValueChangedCallback(OnMusicVolumeChanged);

        if (_sfxVolumeSlider != null)
            _sfxVolumeSlider.RegisterValueChangedCallback(OnSFXVolumeChanged);

        if (_voiceVolumeSlider != null)
            _voiceVolumeSlider.RegisterValueChangedCallback(OnVoiceVolumeChanged);

        if (_closeButton != null)
            _closeButton.clicked += OnCloseButtonClicked;
    }

    private void UnregisterCallbacks()
    {
        if (_masterVolumeSlider != null)
            _masterVolumeSlider.UnregisterValueChangedCallback(OnMasterVolumeChanged);

        if (_musicVolumeSlider != null)
            _musicVolumeSlider.UnregisterValueChangedCallback(OnMusicVolumeChanged);

        if (_sfxVolumeSlider != null)
            _sfxVolumeSlider.UnregisterValueChangedCallback(OnSFXVolumeChanged);

        if (_voiceVolumeSlider != null)
            _voiceVolumeSlider.UnregisterValueChangedCallback(OnVoiceVolumeChanged);

        if (_closeButton != null)
            _closeButton.clicked -= OnCloseButtonClicked;
    }

    private void LoadSettings()
    {
        if (!_saveToPlayerPrefs) return;

        float masterVol = PlayerPrefs.GetFloat(MasterVolumeKey, 0.7f);
        float musicVol = PlayerPrefs.GetFloat(MusicVolumeKey, 0.8f);
        float sfxVol = PlayerPrefs.GetFloat(SFXVolumeKey, 0.9f);
        float voiceVol = PlayerPrefs.GetFloat(VoiceVolumeKey, 1.0f);

        if (_masterVolumeSlider != null) _masterVolumeSlider.value = masterVol;
        if (_musicVolumeSlider != null) _musicVolumeSlider.value = musicVol;
        if (_sfxVolumeSlider != null) _sfxVolumeSlider.value = sfxVol;
        if (_voiceVolumeSlider != null) _voiceVolumeSlider.value = voiceVol;
    }

    private void SaveSettings(string key, float value)
    {
        if (!_saveToPlayerPrefs) return;
        PlayerPrefs.SetFloat(key, value);
        PlayerPrefs.Save();
    }

    #region Volume Change Handlers

    private void OnMasterVolumeChanged(ChangeEvent<float> evt)
    {
        SaveSettings(MasterVolumeKey, evt.newValue);
        ApplyAudioSettings();
        Debug.Log($"Settings: Master Volume changed to {evt.newValue:F2}");
    }

    private void OnMusicVolumeChanged(ChangeEvent<float> evt)
    {
        SaveSettings(MusicVolumeKey, evt.newValue);
        ApplyAudioSettings();
        Debug.Log($"Settings: Music Volume changed to {evt.newValue:F2}");
    }

    private void OnSFXVolumeChanged(ChangeEvent<float> evt)
    {
        SaveSettings(SFXVolumeKey, evt.newValue);
        ApplyAudioSettings();
        Debug.Log($"Settings: SFX Volume changed to {evt.newValue:F2}");
    }

    private void OnVoiceVolumeChanged(ChangeEvent<float> evt)
    {
        SaveSettings(VoiceVolumeKey, evt.newValue);
        ApplyAudioSettings();
        Debug.Log($"Settings: Voice Volume changed to {evt.newValue:F2}");
    }

    #endregion

    private void ApplyAudioSettings()
    {
        // Здесь будет логика применения настроек звука
        // Например: AudioMixer.SetFloat("MasterVol", Mathf.Log10(_masterVolumeSlider.value) * 20);
        Debug.Log("Settings: Applying audio settings...");
    }

    private void OnCloseButtonClicked()
    {
        if (_uiManager != null)
        {
            _uiManager.CloseOverlay();
        }
        else
        {
            Debug.LogWarning("SettingsController: UIManager не найден!");
        }
    }
}