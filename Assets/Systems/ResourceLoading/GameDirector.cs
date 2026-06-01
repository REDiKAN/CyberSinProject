using System;
using CustomLogger;
using DialogueSystem;
using DialogueSystem.ResourceLoading;
using Systems.ResourceLoading.Pools;
using Systems.UI.Messenger;
using Systems.UI.Novel;
using DialogueSystem.Editor.UI;
using Systems.UI.Core; // Добавлено для GameScreen
using UnityEngine;

namespace Systems.ResourceLoading
{
    [DefaultExecutionOrder(-1000)]
    public class GameDirector : MonoBehaviour
    {
        [Header("Core Systems")]
        [SerializeField] private DialogueManager _dialogueManager;
        [SerializeField] private UIManager _uiManager;

        [Header("UI Controllers (Тяжелые)")]
        [SerializeField] private ChatUIController _chatUI;
        [SerializeField] private NovellUiController _novellUI;

        [Header("UI Controllers (Легкие)")]
        [SerializeField] private MainMenuController _mainMenu;
        [SerializeField] private PauseMenuController _pauseMenu;
        [SerializeField] private SettingsController _settings;

        [Header("Настройки пула")]
        [SerializeField] private long _spritePoolMaxMB = 2048;

        private CharacterSpritePool _spritePool;

        private void Awake() => DontDestroyOnLoad(gameObject);

        private async void Start()
        {
            CUL.Log("=== НАЧАЛО ИНИЦИАЛИЗАЦИИ ===");

            try
            {
                var rls = ResourceLoadingSystem.Instance;
                await rls.InitializeAsync();
                
                // Phase 2: Инициализация ядра UI
                _uiManager.InitializeUIManager();
                CUL.Log("UIManager инициализирован.");

                // Phase 3: Инициализация всех UI контроллеров
                _chatUI.Construct(rls.ResourceLoader);
                _novellUI.Construct(rls.ResourceLoader);
                
                _mainMenu.Initialize(_uiManager);
                _pauseMenu.Initialize(_uiManager);
                _settings.Initialize(_uiManager);

                // Подписываемся на кнопку "Играть"
                _mainMenu.OnPlayRequested += StartGameFlow;
                CUL.Log("Все UI контроллеры подключены.");

                // Phase 4: DialogueManager & Pools
                var provider = new DialogueResourceProvider(rls.ResourceLoader);
                await provider.WaitUntilInitializedAsync();
                _dialogueManager.Construct(provider, _chatUI, _novellUI, _uiManager);
                
                _spritePool = new CharacterSpritePool(rls.ResourceLoader, _spritePoolMaxMB * 1024 * 1024);
                _dialogueManager.SetSpritePool(_spritePool);

                CUL.Success("=== ИНИЦИАЛИЗАЦИЯ ЗАВЕРШЕНА ===");

                // Phase 5: Открываем главное меню (Ждем действий игрока)
                _uiManager.SwitchScreen(GameScreen.MainMenu);
            }
            catch (Exception ex)
            {
                CUL.LogError($"КРИТИЧЕСКАЯ ОШИБКА: {ex.Message}\n{ex.StackTrace}");
                enabled = false;
            }
        }

        /// <summary>
        /// Вызывается, когда игрок жмет "Играть" в главном меню.
        /// </summary>
        private void StartGameFlow()
        {
            CUL.Log("Запуск игрового процесса...");

            // Если RDS подключен (стандартный игровой процесс)
            if (_dialogueManager != null)
            {
                // Отдаем команду RDS начать диалог.
                // RDS сам считает первый узел и вызовет _uiManager.SwitchScreen() с нужным экраном.
                _dialogueManager.BeginDialogue();
            }
            else
            {
                // Фолбэк для тестовых сцен: если DialogueManager отключен/удален со сцены,
                // принудительно открываем нужный экран, чтобы игра не зависла в главном меню.
                CUL.LogWarning("[GameDirector] DialogueManager не назначен! Запускаем резервный тестовый режим.");
                
                // Здесь вы можете указать GameScreen.Chat или GameScreen.Novell в зависимости от того, 
                // какой UI вы сейчас верстаете/тестируете
                _uiManager.SwitchScreen(GameScreen.Novell); 
            }
        }

        private void OnDestroy()
        {
            if (_mainMenu != null) _mainMenu.OnPlayRequested -= StartGameFlow;
            _spritePool?.Clear();
        }
    }
}