using UnityEngine;
using UnityEngine.UIElements;
using System.Collections;
using System;

namespace UI.NovellScreen
{
    /// <summary>
    /// Контроллер интерфейса классической новеллы.
    /// Работает в связке с UIManager. Инициализируется при открытии экрана Novell.
    /// </summary>
    public class NovellUiController : MonoBehaviour
    {
        public static NovellUiController Instance { get; private set; }

        [Header("Links")]
        [Tooltip("Ссылка на UIManager для отслеживания смены экранов.")]
        [SerializeField] private UIManager _uiManager;

        [Header("Настройки текста")]
        [Tooltip("Скорость печати текста (секунды на символ).")]
        [SerializeField] private float _typingSpeed = 0.05f;
        
        [Tooltip("Задержка перед началом печати текста.")]
        [SerializeField] private float _startDelay = 0.1f;

        #region События

        public event Action OnTextFinished;
        public event Action OnTextStarted;
        public event Action<Sprite> OnCharacterChanged;
        public event Action OnDemoStarted; // Событие старта демо (как в чате)
        public event Action OnDemoFinished;

        #endregion

        #region Приватные поля

        private VisualElement _root; // Корень ЭКРАНА НОВЕЛЛЫ, не всего UIDocument
        private Label _nameLabel;
        private Label _textLabel;
        private Image _backgroundImage;
        
        private Coroutine _typingCoroutine;
        private Coroutine _demoCoroutine;
        private bool _isSkipping = false;
        private bool _isDemoStarted = false;

        #endregion

        #region Инициализация

        private void Awake()
        {
            // Синглтон
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            // Автопоиск UIManager, если не назначен
            if (_uiManager == null)
            {
                _uiManager = FindObjectOfType<UIManager>();
            }

            if (_uiManager != null)
            {
                // Подписываемся на смену экрана
                _uiManager.OnScreenChanged += HandleScreenChanged;
            }
            else
            {
                Debug.LogError("[NovellUiController] UIManager не найден на сцене!");
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            
            if (_uiManager != null)
            {
                _uiManager.OnScreenChanged -= HandleScreenChanged;
            }
        }

        /// <summary>
        /// Обработчик события смены экрана от UIManager.
        /// </summary>
        private void HandleScreenChanged(GameScreen screen, VisualElement screenRoot)
        {
            // Нас интересует только экран Новеллы
            if (screen == GameScreen.Novell)
            {
                // screenRoot - это именно контейнер экрана NovellScreen, внутри которого лежат BG, Name, Text
                InitializeUI(screenRoot);
                
                // Запускаем демо один раз при первом заходе
                if (!_isDemoStarted)
                {
                    StartDemo();
                    _isDemoStarted = true;
                }
            }
        }

        /// <summary>
        /// Инициализация ссылок на UI элементы внутри экрана Новеллы.
        /// </summary>
        public void InitializeUI(VisualElement screenRoot)
        {
            _root = screenRoot;

            // Ищем элементы ТОЛЬКО внутри экрана Новеллы
            _backgroundImage = _root.Q<Image>("BG");
            _nameLabel = _root.Q<Label>("Name");
            _textLabel = _root.Q<Label>("Text");

            if (_nameLabel == null || _textLabel == null || _backgroundImage == null)
            {
                Debug.LogWarning("[NovellUiController] Не все элементы найдены (BG, Name, Text) в корне NovellScreen.");
            }
        }

        #endregion

        #region Публичное API

        /// <summary>
        /// Показать диалог (Say).
        /// </summary>
        public void Say(string text, string speakerName = null, Sprite characterSprite = null)
        {
            if (characterSprite != null) SetCharacterSprite(characterSprite);
            SetSpeakerName(speakerName);
            
            if (_typingCoroutine != null) StopCoroutine(_typingCoroutine);
            _typingCoroutine = StartCoroutine(TypeTextRoutine(text));
        }

        public void SkipTyping() => _isSkipping = true;

        public void SetCharacterSprite(Sprite sprite)
        {
            if (_backgroundImage != null)
            {
                _backgroundImage.sprite = sprite;
                OnCharacterChanged?.Invoke(sprite);
            }
        }

        public void SetSpeakerName(string name)
        {
            if (_nameLabel != null)
            {
                if (string.IsNullOrEmpty(name))
                {
                    _nameLabel.style.display = DisplayStyle.None;
                }
                else
                {
                    _nameLabel.text = name;
                    _nameLabel.style.display = DisplayStyle.Flex;
                }
            }
        }

        // Методы Show/HideDialogue здесь не нужны, так как UIManager сам переключает экраны (Display: None/Flex)

        #endregion

        #region Публичное API: Демо (аналог чата)

        public void StartDemo()
        {
            //if (_demoCoroutine != null) StopCoroutine(_demoCoroutine);
            //_demoCoroutine = StartCoroutine(DemoRoutine());
        }

        public void StopDemo()
        {
            if (_demoCoroutine != null)
            {
                StopCoroutine(_demoCoroutine);
                _demoCoroutine = null;
                OnDemoFinished?.Invoke();
            }
        }

        private IEnumerator DemoRoutine()
        {
            OnDemoStarted?.Invoke();
            
            // Загрузка тестового спрайта (как в чате)
            var testSprite = Resources.Load<Sprite>("Characters/Shasha/Avatars/01"); // Пример пути
            
            yield return new WaitForSeconds(1f);
            
            // Фраза 1
            Say("Это режим визуальной новеллы.", "Система");
            while (_typingCoroutine != null) yield return null; // Ждем окончания печати
            
            yield return new WaitForSeconds(1f);
            
            // Фраза 2
            Say("Здесь нет истории сообщений. Только текущая реплика.", "Дизайнер", testSprite);
            while (_typingCoroutine != null) yield return null;
            
            yield return new WaitForSeconds(1f);
            
            // Фраза 3
            Say("Но архитектура управления UI такая же, как и в чате!", "Программист");
            while (_typingCoroutine != null) yield return null;

            OnDemoFinished?.Invoke();
        }

        #endregion

        #region Корутины

        private IEnumerator TypeTextRoutine(string text)
        {
            OnTextStarted?.Invoke();
            
            if (_textLabel != null) _textLabel.text = "";
            
            if (_startDelay > 0) yield return new WaitForSeconds(_startDelay);

            _isSkipping = false;

            foreach (char c in text)
            {
                if (_isSkipping)
                {
                    _textLabel.text = text;
                    break;
                }
                
                _textLabel.text += c;
                yield return new WaitForSeconds(_typingSpeed);
            }
            
            _textLabel.text = text; 
            _typingCoroutine = null;
            OnTextFinished?.Invoke();
        }

        #endregion
    }
}