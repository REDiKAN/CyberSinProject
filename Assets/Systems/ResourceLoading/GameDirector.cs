using System;
using CustomLogger;
using DialogueSystem;
using DialogueSystem.ResourceLoading;
using Systems.ResourceLoading.Pools;
using Systems.UI.Messenger;
using Systems.UI.Novel;
using UnityEngine;

namespace Systems.ResourceLoading
{
    /// <summary>
    /// Единый оркестратор игровой сцены. 
    /// DefaultExecutionOrder(-1000) гарантирует, что Start() отработает раньше всех остальных компонентов.
    /// Живёт в DontDestroyOnLoad.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class GameDirector : MonoBehaviour
    {
        [Header("Системы (назначить в инспекторе)")]
        [SerializeField] private ChatUIController _chatUI;
        [SerializeField] private NovellUiController _novellUI;
        [SerializeField] private DialogueManager _dialogueManager;
        [SerializeField] private UIManager _uiManager;

        [Header("Настройки пула спрайтов")]
        [Tooltip("Максимальный размер пула в МБ")]
        [SerializeField] private long _spritePoolMaxMB = 2048;

        private CharacterSpritePool _spritePool;
        private bool _isInitialized = false;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        private async void Start()
        {
            CUL.Log("[GameDirector] === НАЧАЛО ИНИЦИАЛИЗАЦИИ ===");

            try
            {
                // Phase 1: Проверка сериализованных полей
                if (!ValidateSerializedFields())
                {
                    CUL.LogError("[GameDirector] Не все обязательные поля назначены в инспекторе!");
                    enabled = false;
                    return;
                }

                // Phase 2: ResourceLoadingSystem
                var rls = ResourceLoadingSystem.Instance;
                if (rls == null)
                {
                    CUL.LogError("[GameDirector] ResourceLoadingSystem.Instance == null!");
                    enabled = false;
                    return;
                }

                await rls.InitializeAsync();
                if (!rls.IsInitialized)
                {
                    CUL.LogError("[GameDirector] ResourceLoadingSystem не инициализировался!");
                    enabled = false;
                    return;
                }
                CUL.Log("[GameDirector] Phase 2: ResourceLoadingSystem готов.");

                // Phase 3: Wire UI Controllers
                _chatUI.Construct(rls.ResourceLoader);
                _novellUI.Construct(rls.ResourceLoader);
                CUL.Log("[GameDirector] Phase 3: UI Controllers wired.");

                // Phase 4: DialogueManager
                var provider = new DialogueResourceProvider(rls.ResourceLoader);
                await provider.WaitUntilInitializedAsync();
                _dialogueManager.Construct(provider, _chatUI, _novellUI, _uiManager);
                CUL.Log("[GameDirector] Phase 4: DialogueManager wired.");

                // Phase 5: CharacterSpritePool
                long maxBytes = _spritePoolMaxMB * 1024 * 1024;
                _spritePool = new CharacterSpritePool(rls.ResourceLoader, maxBytes);
                _dialogueManager.SetSpritePool(_spritePool);
                CUL.Log($"[GameDirector] Phase 5: CharacterSpritePool создан (лимит: {_spritePoolMaxMB}MB).");

                _isInitialized = true;
                CUL.Success("[GameDirector] === ИНИЦИАЛИЗАЦИЯ ЗАВЕРШЕНА ===");

                // Phase 6: Launch
                _dialogueManager.BeginDialogue();
                CUL.Log("[GameDirector] Phase 6: DialogueManager.BeginDialogue() вызван.");
            }
            catch (Exception ex)
            {
                CUL.LogError($"[GameDirector] КРИТИЧЕСКАЯ ОШИБКА: {ex.Message}\n{ex.StackTrace}");
                enabled = false;
            }
        }

        private bool ValidateSerializedFields()
        {
            bool valid = true;
            if (_chatUI == null) { CUL.LogError("[GameDirector] _chatUI не назначен!"); valid = false; }
            if (_novellUI == null) { CUL.LogError("[GameDirector] _novellUI не назначен!"); valid = false; }
            if (_dialogueManager == null) { CUL.LogError("[GameDirector] _dialogueManager не назначен!"); valid = false; }
            if (_uiManager == null) { CUL.LogError("[GameDirector] _uiManager не назначен!"); valid = false; }
            return valid;
        }

        private void OnDestroy()
        {
            _spritePool?.Clear();
        }
    }
}