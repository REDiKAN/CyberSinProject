// Assets/UI/MobilePhoneMessager/ChatUIController.cs

using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using CustomLogger;
using DialogueSystem.Editor.UI;
using Systems.ResourceLoading.Core;
using UI.MobilePhoneMessager;
using UnityEngine;
using UnityEngine.UIElements;
using IncomeMessage = Systems.UI.Messenger.Components.Messages.IncomeMessage;
using IncomeMessageImage = Systems.UI.Messenger.Components.Messages.IncomeMessageImage;
using OptionButton = Systems.UI.Messenger.Components.Messages.OptionButton;
using UserMessage = Systems.UI.Messenger.Components.Messages.UserMessage; // Добавлено

namespace Systems.UI.Messenger
{
    /// <summary>
    /// Публичный контроллер чат-интерфейса.
    /// Предоставляет API для управления сообщениями, опциями и диалоговыми сценариями.
    /// </summary>
    public class ChatUIController : MonoBehaviour
    {
        /// <summary>
        /// Глобальная ссылка на экземпляр контроллера.
        /// </summary>
        public static ChatUIController Instance { get; private set; }

        [Header("Ссылки")]
        [SerializeField] private UIManager _uiManager;

        [Header("Настройки задержек")]
        [SerializeField] private float _defaultDelayBetweenMessages = 1.0f;
        [SerializeField] private bool _useDynamicTypingDelay = true;
        [SerializeField] private float _typingSpeedFactor = 0.05f;
        [SerializeField] private float _fixedTypingDelay = 1.5f;
        [SerializeField] private float _userMessageDelay = 0.3f;

        [Header("Лимиты и контент")]
        [SerializeField] private int _maxMessages = 50;
        [SerializeField] private string _defaultIncomeSenderName = "Отправитель";
        [SerializeField] private string _defaultUserSenderName = "Пользователь";
        [SerializeField] private Sprite _defaultAvatar;
        [SerializeField] private Sprite testImage;
        [SerializeField] private bool _demoOn = true;

        [Header("Ввод")]
        [SerializeField] private float _scrollDebounceMs = 250f;

        #region События
        /// <summary> Вызывается при отправке входящего изображения. </summary>
        public event Action<Sprite, string> OnIncomeImageSent;
        /// <summary> Вызывается при отправке входящего текстового сообщения. </summary>
        public event Action<string, string> OnIncomeMessageSent;
        /// <summary> Вызывается при отправке сообщения пользователем. </summary>
        public event Action<string> OnUserMessageSent;
        /// <summary> Вызывается при отображении панели выбора вариантов. </summary>
        public event Action OnOptionsShown;
        /// <summary> Вызывается при выборе опции пользователем (индекс, текст). </summary>
        public event Action<int, string> OnOptionSelected;
        /// <summary> Вызывается после полной очистки истории чата. </summary>
        public event Action OnMessagesCleared;
        /// <summary> Событие начала демонстрационного режима. </summary>
        public event Action OnDemoStarted;
        /// <summary> Событие завершения демонстрационного режима. </summary>
        public event Action OnDemoFinished;
        /// <summary> Сигнал для продвижения диалога вперед. </summary>
        public event Action OnUserAdvanceInput;
        #endregion

        #region Публичные свойства
        public float DefaultDelayBetweenMessages { get => _defaultDelayBetweenMessages; set => _defaultDelayBetweenMessages = value; }
        public bool UseDynamicTypingDelay { get => _useDynamicTypingDelay; set => _useDynamicTypingDelay = value; }
        public float TypingSpeedFactor { get => _typingSpeedFactor; set => _typingSpeedFactor = value; }
        public float FixedTypingDelay { get => _fixedTypingDelay; set => _fixedTypingDelay = value; }
        #endregion

        private VisualElement _messageHandler;
        private VisualElement _optionContainer;
        private VisualElement _contentContainer;
        private VisualElement _rootVisualElement;
        private int _messageCount = 0;
        private Coroutine _demoCoroutine;
        private bool _isDemoStarted = false;
        private IResourceLoader _resourceLoader;
        private bool _isAdvanceInputEnabled = false;
        private readonly List<Coroutine> _activeMessageRoutines = new List<Coroutine>();

        /// <summary>
        /// Запускает корутину с сохранением ссылки для последующей очистки.
        /// </summary>
        private void StartTrackedCoroutine(IEnumerator routine)
        {
            var coroutine = StartCoroutine(routine);
            _activeMessageRoutines.Add(coroutine);
        }

        /// <summary>
        /// Внедряет зависимость загрузчика ресурсов.
        /// </summary>
        public void Construct(IResourceLoader resourceLoader)
        {
            _resourceLoader = resourceLoader ?? throw new ArgumentNullException(nameof(resourceLoader));
            CUL.SLog("Загрузчик ресурсов успешно внедрен через Construct", this);
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (Instance != this)
            {
                CUL.SLog("Удаление дубликата контроллера чата", this);
                Destroy(gameObject);
                return;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_uiManager != null) _uiManager.OnScreenChanged -= HandleScreenChanged;
            if (_rootVisualElement != null) _rootVisualElement.UnregisterCallback<PointerUpEvent>(OnRootPointerUp);
        }

        private async void Start()
        {
            if (_resourceLoader == null)
            {
                CUL.Log("IResourceLoader не внедрён, запуск автоматического поиска кэша ассетов...", this);
                await WaitForAssetCacheAndCreateLoaderAsync();
            }

            if (_uiManager == null) _uiManager = FindAnyObjectByType<UIManager>();

            if (_uiManager != null)
            {
                _uiManager.OnScreenChanged += HandleScreenChanged;
                TryInitializeFromCurrentScreen();
            }
            else
            {
                CUL.LogWarning("UIManager не найден! Запуск в fallback режиме (UI может не инициализироваться корректно).", this);
                InitializeUI();
            }

            DialogueInputUtility.ScrollDebounceMs = _scrollDebounceMs;
        }

        /// <summary>
        /// Асинхронно ожидает инициализацию кэша ассетов и создает загрузчик.
        /// </summary>
        private async Task WaitForAssetCacheAndCreateLoaderAsync()
        {
            try
            {
                CUL.SLog("Ожидание инициализации ProjectAssetCache...", this);
                var cache = await ProjectAssetCache.GetInstanceAsync();
                
                if (cache == null)
                {
                    CUL.LogError("Не удалось получить ProjectAssetCache.Instance. Загрузка ресурсов будет недоступна.", this);
                    return;
                }
                
                while (!cache.IsInitialized) await Task.Yield();

                _resourceLoader = new ProjectResourceLoader(cache);
                CUL.Success("ProjectResourceLoader успешно создан и готов к работе", this);
            }
            catch (Exception e)
            {
                CUL.LogError($"Ошибка при создании ProjectResourceLoader: {e.Message}", this);
            }
        }

        /// <summary>
        /// Пытается инициализировать UI, если текущий экран — это чат.
        /// </summary>
        private void TryInitializeFromCurrentScreen()
        {
            if (_uiManager == null || _uiManager.CurrentScreen != GameScreen.Chat) return;

            var currentScreenRoot = _uiManager.GetCurrentScreenElement();
            if (currentScreenRoot == null)
            {
                CUL.LogWarning("UIManager сообщает об активном экране чата, но Root элемент отсутствует.", this);
                return;
            }

            InitializeUI(currentScreenRoot);

            if (_demoOn && !_isDemoStarted)
            {
                StartDemo();
                _isDemoStarted = true;
            }
        }

        private void HandleScreenChanged(GameScreen screen, VisualElement screenRoot)
        {
            if (screen == GameScreen.Chat)
            {
                InitializeUI(screenRoot);
                if (_demoOn && !_isDemoStarted)
                {
                    StartDemo();
                    _isDemoStarted = true;
                }
            }
        }

        private void Update()
        {
            if (gameObject.activeInHierarchy && _rootVisualElement != null && _isAdvanceInputEnabled)
            {
                if (DialogueInputUtility.CheckAdvanceInput()) OnUserAdvanceInput?.Invoke();
            }
        }

        /// <summary>
        /// Включает или выключает возможность продвижения диалога вводом пользователя.
        /// </summary>
        public void SetAdvanceInputEnabled(bool enabled)
        {
            _isAdvanceInputEnabled = enabled;
            DialogueInputUtility.SetInputEnabled(enabled);
            CUL.SLog($"Прослушивание ввода для диалога: {enabled}", this);
        }

        #region Публичное API: Сообщения
        public void SendIncomeMessageImage(Sprite image, string senderName = null, Sprite avatar = null, int? delayMs = null)
            => StartTrackedCoroutine(SendIncomeMessageImageRoutine(image, senderName, avatar, delayMs));

        public void SendIncomeMessage(string text, string senderName = null, Sprite avatar = null, int? delayMs = null)
            => StartTrackedCoroutine(SendIncomeMessageRoutine(text, senderName, avatar, delayMs));

        public void SendUserMessage(string text, int? delayMs = null)
            => StartTrackedCoroutine(SendUserMessageRoutine(text, delayMs));

        /// <summary>
        /// Проверяет количество сообщений и удаляет старые при превышении лимита.
        /// </summary>
        private void EnforceMessageLimit()
        {
            if (_maxMessages <= 0 || _messageHandler == null) return;
            while (_messageCount > _maxMessages && _messageHandler.childCount > 0)
            {
                _messageHandler.RemoveAt(0);
                _messageCount--;
            }
        }
        #endregion

        #region Публичное API: Опции
        /// <summary> Отображает кнопки выбора для пользователя. </summary>
        public void ShowOptions(params string[] options) => StartCoroutine(ShowOptionsRoutine(options));

        /// <summary> CustomYieldInstruction для ожидания выбора пользователя в корутине. </summary>
        public WaitForChatInput WaitForInput(params string[] options)
        {
            ShowOptions(options);
            return new WaitForChatInput(this);
        }

        /// <summary> Скрывает панель выбора вариантов. </summary>
        public void HideOptionsPanel() => _contentContainer?.RemoveFromClassList("UserMessageSelect");
        #endregion

        #region Публичное API: Управление
        /// <summary>
        /// Выполняет поиск и привязку VisualElements чата.
        /// </summary>
        public void InitializeUI(VisualElement screenRoot = null)
        {
            VisualElement root;
            if (screenRoot != null) root = screenRoot;
            else
            {
                var uidocument = GetComponent<UIDocument>();
                if (uidocument == null) return;
                root = uidocument.rootVisualElement;
            }

            _rootVisualElement = root;
            _messageHandler = root.Q<VisualElement>("MessageHandler");
            _optionContainer = root.Q<VisualElement>("OptionContainer");
            _contentContainer = root.Q<VisualElement>("ContentContainer");

            if (_messageHandler == null || _optionContainer == null || _contentContainer == null)
                CUL.LogWarning("При инициализации UI найдены не все элементы (проверьте имена в UXML)", this);

            if (_rootVisualElement != null)
            {
                _rootVisualElement.UnregisterCallback<PointerUpEvent>(OnRootPointerUp);
                _rootVisualElement.RegisterCallback<PointerUpEvent>(OnRootPointerUp);
            }
        }

        /// <summary>
        /// Полностью очищает историю сообщений и прерывает активные очереди вывода.
        /// </summary>
        public void ClearAllMessages()
        {
            foreach (var routine in _activeMessageRoutines)
            {
                if (routine != null) StopCoroutine(routine);
            }
            _activeMessageRoutines.Clear();

            if (_messageHandler != null) _messageHandler.Clear();
            _messageCount = 0;

            OnMessagesCleared?.Invoke();
            CUL.Log("История чата очищена", this);
        }

        /// <summary>
        /// Загружает аватар персонажа через систему ресурсов.
        /// </summary>
        public Sprite LoadAvatar(string characterName, string avatarId)
        {
            var path = $"Characters/{characterName}/Avatars/{avatarId}";
            
            if (_resourceLoader == null || !_resourceLoader.IsInitialized)
            {
                CUL.LogWarning($"ResourceLoader не готов. Загрузка '{path}' выполняется через запасной кэш.", this);
                return ProjectAssetCache.Instance.GetAsset<Sprite>(path);
            }
            
            var task = _resourceLoader.LoadAsync<Sprite>(path);
            task.Wait();
            return task.Result;
        }
        #endregion

        #region Демонстрационный режим
        public void StartDemo()
        {
            if (_demoCoroutine != null) StopCoroutine(_demoCoroutine);
            _demoCoroutine = StartCoroutine(DemoRoutine());
            CUL.Log("Запущен демонстрационный режим чата", this);
        }

        private IEnumerator DemoRoutine()
        {
            OnDemoStarted?.Invoke();
            ClearAllMessages();
            
            if (_resourceLoader != null && !_resourceLoader.IsInitialized)
                yield return new WaitUntil(() => _resourceLoader.IsInitialized);
            
            var avatarAlise = LoadAvatar("Alise", "01");
            
            yield return SendIncomeMessageImageRoutine(testImage, "Алиса", avatarAlise, 1000);
            yield return SendIncomeMessageRoutine("Привет! Я собака - ты собака. 🐷", "Алиса", avatarAlise, 1000);
            yield return SendUserMessageRoutine("Ну дарова", 1000);
            
            yield return new WaitForSeconds(1.0f);
            int selectedIndex = -1;
            Action<int, string> handler = (index, text) => selectedIndex = index;
            OnOptionSelected += handler;
            
            ClearAllOptions();
            ShowOptions("Что как?", "Как настроение?");
            yield return new WaitForChatInput(this);
            
            if (selectedIndex == 0)
            {
                HideOptionsPanel();
                yield return SendUserMessageRoutine("Что как?", 1000);
            }
            else
            {
                yield return SendUserMessageRoutine("Как настроение?", 1000);
            }
            
            OnOptionSelected -= handler;
            yield return SendIncomeMessageRoutine("У меня всё хорошо", "Алиса", avatarAlise, 1000);
            OnDemoFinished?.Invoke();
            CUL.Success("Демонстрационный режим чата завершен", this);
        }
        #endregion

        #region Внутренняя логика и хелперы
        private float CalculateDelay(int? manualDelayMs, string text)
        {
            if (manualDelayMs.HasValue) return manualDelayMs.Value / 1000f;
            if (_useDynamicTypingDelay) return Mathf.Max(_defaultDelayBetweenMessages, text.Length * _typingSpeedFactor);
            return _fixedTypingDelay;
        }

        private IEnumerator SendIncomeMessageRoutine(string text, string senderName, Sprite avatar, int? delayMs)
        {
            float delay = CalculateDelay(delayMs, text);
            if (delay > 0) yield return new WaitForSeconds(delay);
            var payload = new MessagePayload(text, senderName ?? _defaultIncomeSenderName, avatar ?? _defaultAvatar);
            CreateIncomeMessage(payload);
            OnIncomeMessageSent?.Invoke(text, payload.SenderName);
        }

        private IEnumerator SendIncomeMessageImageRoutine(Sprite image, string senderName, Sprite avatar, int? delayMs)
        {
            float delay = delayMs.HasValue ? delayMs.Value / 1000f : _defaultDelayBetweenMessages;
            if (delay > 0) yield return new WaitForSeconds(delay);
            var payload = new ImageMessagePayload(senderName ?? _defaultIncomeSenderName, avatar ?? _defaultAvatar, image);
            CreateIncomeMessageImage(payload);
            OnIncomeImageSent?.Invoke(image, payload.SenderName);
        }

        private IEnumerator SendUserMessageRoutine(string text, int? delayMs)
        {
            float delay = delayMs.HasValue ? delayMs.Value / 1000f : _userMessageDelay;
            if (delay > 0) yield return new WaitForSeconds(delay);
            var payload = new MessagePayload(text, _defaultUserSenderName, _defaultAvatar);
            CreateUserMessage(payload);
            OnUserMessageSent?.Invoke(text);
        }

        private IEnumerator ShowOptionsRoutine(string[] options)
        {
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                // Теперь метод существует и ошибка исчезнет
                CreateOptionButton(options[i], () =>
                {
                    HideOptionsPanel();
                    OnOptionSelected?.Invoke(index, options[index]);
                });
            }
            _contentContainer?.AddToClassList("UserMessageSelect");
            OnOptionsShown?.Invoke();
            yield break;
        }

        private OptionButton CreateOptionButton(string buttonText, Action onClick)
        {
            var button = new OptionButton { ButtonText = buttonText };
            button.AddToClassList("OptionButtonStyle");
            button.OnClick += onClick;
            _optionContainer?.Add(button);
            return button;
        }

        private IncomeMessage CreateIncomeMessage(MessagePayload payload)
        {
            if (_messageHandler == null)
            {
                CUL.LogWarning("MessageHandler отсутствует, попытка переинициализации...", this);
                InitializeUI();
                if (_messageHandler == null) return null;
            }
            var message = new IncomeMessage();
            ApplyPayload(message, payload, _defaultIncomeSenderName);
            _messageHandler.Add(message);
            _messageCount++;
            EnforceMessageLimit();
            return message;
        }

        private IncomeMessageImage CreateIncomeMessageImage(ImageMessagePayload payload)
        {
            if (_messageHandler == null) { InitializeUI(); if (_messageHandler == null) return null; }
            var message = new IncomeMessageImage();
            ApplyPayload(message, payload, _defaultIncomeSenderName);
            message.Image = payload.Image;
            _messageHandler.Add(message);
            _messageCount++;
            EnforceMessageLimit();
            return message;
        }

        private UserMessage CreateUserMessage(MessagePayload payload)
        {
            if (_messageHandler == null) { InitializeUI(); if (_messageHandler == null) return null; }
            var message = new UserMessage();
            ApplyPayload(message, payload, _defaultUserSenderName);
            _messageHandler.Add(message);
            _messageCount++;
            EnforceMessageLimit();
            return message;
        }

        private void ApplyPayload(Systems.UI.Messenger.Components.Messages.MessageCustomElement m, MessagePayload p, string d)
        {
            m.MessageText = p.Text ?? "";
            m.Name = !string.IsNullOrEmpty(p.SenderName) ? p.SenderName : d;
            m.AvatarSprite = p.Avatar;
        }

        public void ClearAllOptions() => _optionContainer?.Clear();

        private void OnRootPointerUp(PointerUpEvent evt)
        {
            if (evt.target is Button || evt.target is TextField || evt.target is Slider) return;
            if (_isAdvanceInputEnabled) OnUserAdvanceInput?.Invoke();
        }
        #endregion

        #region Вспомогательные классы
        /// <summary>
        /// Позволяет корутине ждать, пока пользователь не выберет вариант ответа.
        /// </summary>
        public class WaitForChatInput : CustomYieldInstruction
        {
            private bool _received = false;
            private Action<int, string> _h;
            private ChatUIController _c;
            public WaitForChatInput(ChatUIController c)
            {
                _c = c;
                _h = (i, t) => { _received = true; _c.OnOptionSelected -= _h; };
                _c.OnOptionSelected += _h;
            }
            public override bool keepWaiting => !_received;
        }
        #endregion
    }
}