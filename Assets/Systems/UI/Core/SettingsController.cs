using UnityEngine;

/// <summary>
/// Контроллер экрана настроек.
/// Содержит публичные методы для вызова через UIInteractionManager.
/// </summary>
public class SettingsController : MonoBehaviour
{
    private UIManager _uiManager;

    private void Awake()
    {
        _uiManager = FindAnyObjectByType<UIManager>();
        if (_uiManager == null)
        {
            Debug.LogError("SettingsController: UIManager не найден!");
        }
    }

    /// <summary>
    /// Закрывает настройки. Вызывается через UIInteractionManager.
    /// </summary>
    public void CloseSettings()
    {
        Debug.Log("Settings: Закрытие настроек");
        if (_uiManager != null)
        {
            _uiManager.CloseCurrentOverlay();
        }
    }

    /// <summary>
    /// Применяет настройки громкости (вызывается при изменении ползунков через UnityEvent).
    /// </summary>
    public void ApplyAudioSettings(float masterVolume, float musicVolume, float sfxVolume, float voiceVolume)
    {
        Debug.Log($"Settings: Применение настроек звука - Master: {masterVolume}, Music: {musicVolume}, SFX: {sfxVolume}, Voice: {voiceVolume}");
        // Здесь будет логика применения настроек звука
        // Например: AudioMixer.SetFloat("MasterVol", Mathf.Log10(masterVolume) * 20);
    }
}