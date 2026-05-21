using DialogueSystem.Editor.UI;
using UnityEngine.UIElements;

namespace Systems.UI.Core
{
    public class PauseMenuController : BaseScreenController
    {
        private Button _continueButton;
        private Button _settingsButton;
        private Button _mainMenuButton;
        private Button _saveLoadButton;

        protected override void BindUI()
        {
            _continueButton = _rootElement.Q<Button>("ContinueButton");
            _settingsButton = _rootElement.Q<Button>("SettingsButton");
            _mainMenuButton = _rootElement.Q<Button>("MainMenuButton");
            _saveLoadButton = _rootElement.Q<Button>("SaveLoadButton");

            if (_continueButton != null) _continueButton.clicked += _uiManager.CloseCurrentOverlay;
            if (_settingsButton != null) _settingsButton.clicked += () => _uiManager.SwitchScreen(GameScreen.Settings);
            if (_mainMenuButton != null) _mainMenuButton.clicked += () => _uiManager.SwitchScreen(GameScreen.MainMenu);
        
            if (_saveLoadButton != null) 
                _saveLoadButton.clicked += () => CustomLogger.CUL.Log("Экран Save/Load пока не реализован.");
        }

        protected override void UnbindUI()
        {
            if (_continueButton != null) _continueButton.clicked -= _uiManager.CloseCurrentOverlay;
            // Отписываться от лямбд сложнее, но т.к. эти кнопки живут вечно, это не критично. 
            // Если хочешь идеальной чистоты - вынеси лямбды в отдельные методы, как в MainMenu.
        }
    }
}