using CustomLogger;
using UnityEngine.UIElements;

namespace Systems.UI.Core
{
    public class SettingsController : BaseScreenController
    {
        private Button _closeButton;
        private Slider _volumeSlider;
        private Slider _textSpeedSlider;
        private DropdownField _resolutionDropdown;

        protected override void BindUI()
        {
            _closeButton = _rootElement.Q<Button>("CloseButton");
            _volumeSlider = _rootElement.Q<Slider>("VolumeSlider");
            _textSpeedSlider = _rootElement.Q<Slider>("TextSpeedSlider");
            _resolutionDropdown = _rootElement.Q<DropdownField>("ResolutionDropdown");

            if (_closeButton != null) _closeButton.clicked += _uiManager.CloseCurrentOverlay;
        
            if (_volumeSlider != null) 
                _volumeSlider.RegisterValueChangedCallback(evt => ApplyAudioSettings(evt.newValue));
            
            if (_textSpeedSlider != null)
                _textSpeedSlider.RegisterValueChangedCallback(evt => ApplyTextSpeed(evt.newValue));
        }

        protected override void UnbindUI()
        {
            if (_closeButton != null) _closeButton.clicked -= _uiManager.CloseCurrentOverlay;
            // Коллбэки Slider'ов отписывать не обязательно, UI Toolkit сам их очистит при уничтожении
        }

        private void ApplyAudioSettings(float volume)
        {
            CUL.Log($"[Settings] Громкость изменена на: {volume}");
            // Здесь будет логика AudioMixer
        }

        private void ApplyTextSpeed(float speed)
        {
            CUL.Log($"[Settings] Скорость текста изменена на: {speed}");
            // Здесь будешь передавать значение в DialogueManager / NovellTextManager
        }
    }
}