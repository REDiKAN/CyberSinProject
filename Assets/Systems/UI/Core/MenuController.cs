using System;
using DialogueSystem.Editor.UI;
using UnityEngine.UIElements;

namespace Systems.UI.Core
{
    public class MainMenuController : BaseScreenController
    {
        // Событие, которое слушает GameDirector, чтобы начать игру
        public event Action OnPlayRequested; 

        private Button _playButton;
        private Button _settingsButton;
        private Button _exitButton;

        protected override void BindUI()
        {
            _playButton = _rootElement.Q<Button>("PlayButton");
            _settingsButton = _rootElement.Q<Button>("SettingsButton");
            _exitButton = _rootElement.Q<Button>("ExitButton");

            if (_playButton != null) _playButton.clicked += HandlePlayClicked;
            if (_settingsButton != null) _settingsButton.clicked += HandleSettingsClicked;
            if (_exitButton != null) _exitButton.clicked += HandleExitClicked;
        }

        protected override void UnbindUI()
        {
            if (_playButton != null) _playButton.clicked -= HandlePlayClicked;
            if (_settingsButton != null) _settingsButton.clicked -= HandleSettingsClicked;
            if (_exitButton != null) _exitButton.clicked -= HandleExitClicked;
        }

        private void HandlePlayClicked()
        {
            CustomLogger.CUL.Log("Main Menu: Play clicked");
            OnPlayRequested?.Invoke(); // Передаем управление GameDirector'у
        }

        private void HandleSettingsClicked() => _uiManager.SwitchScreen(GameScreen.Settings);
    
        private void HandleExitClicked()
        {
            CustomLogger.CUL.Log("Exiting game...");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
        }
    }
}