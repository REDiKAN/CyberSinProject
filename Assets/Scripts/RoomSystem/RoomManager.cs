// Assets/Scripts/RoomSystem/RoomManager.cs
using UnityEngine;
using UnityEngine.UIElements;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Основной менеджер системы комнат
/// Интегрируется с UIManager и DialogueSystem
/// </summary>
public class RoomManager : MonoBehaviour
{
    public static RoomManager Instance { get; private set; }

    [Header("Ссылки на системы")]
    [Tooltip("Ссылка на UIManager для переключения экранов")]
    [SerializeField] private UIManager _uiManager;

    [Tooltip("Ссылка на DialogueManager для диалогов в комнатах")]
    [SerializeField] private DialogueSystem.DialogueManager _dialogueManager;

    [Header("Настройки")]
    [Tooltip("Стартовая комната при запуске игры")]
    [SerializeField] private string _startRoomId = "Corridor";

    [Tooltip("Использовать анимацию перехода между комнатами")]
    [SerializeField] private bool _useTransitionAnimation = true;

    [Tooltip("Время анимации перехода (сек)")]
    [SerializeField] private float _transitionDuration = 1.0f;

    // === События ===
    public event Action<RoomData> OnRoomEntered;
    public event Action<RoomData, RoomData> OnRoomChanged;
    public event Action<string> OnTransitionClicked;

    // === Приватные поля ===
    private RoomData _currentRoom;
    private Dictionary<string, RoomData> _roomCache = new Dictionary<string, RoomData>();
    private VisualElement _roomScreenRoot;
    private VisualElement _backgroundContainer;
    private bool _isTransitioning = false;

    // === Инициализация ===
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

        // Кэшируем все комнаты из Resources
        LoadAllRooms();
    }

    private void Start()
    {
        // Автопоиск UIManager если не назначен
        if (_uiManager == null)
            _uiManager = FindObjectOfType<UIManager>();

        if (_dialogueManager == null)
            _dialogueManager = FindObjectOfType<DialogueSystem.DialogueManager>();

        // Подписка на события UIManager
        if (_uiManager != null)
            _uiManager.OnScreenChanged += HandleScreenChanged;

        // Инициализация стартовой комнаты
        // ? ИСПРАВЛЕНО: вызываем корутину с правильным именем
        StartCoroutine(EnterRoomDelayedCoroutine(_startRoomId, 0.5f));
    }

    private void OnDestroy()
    {
        if (_uiManager != null)
            _uiManager.OnScreenChanged -= HandleScreenChanged;
    }

    // === Публичные методы ===

    /// <summary>
    /// Войти в комнату по ID
    /// </summary>
    public void EnterRoom(string roomId)
    {
        if (_isTransitioning)
        {
            Debug.LogWarning("RoomManager: Переход уже выполняется");
            return;
        }

        if (!_roomCache.TryGetValue(roomId, out RoomData roomData))
        {
            Debug.LogError($"RoomManager: Комната '{roomId}' не найдена!");
            return;
        }

        StartCoroutine(ChangeRoomCoroutine(roomData));
    }

    /// <summary>
    /// Войти в комнату с задержкой
    /// </summary>
    public void EnterRoomDelayed(string roomId, float delay)
    {
        // ? ИСПРАВЛЕНО: вызываем корутину с правильным именем
        StartCoroutine(EnterRoomDelayedCoroutine(roomId, delay));
    }

    /// <summary>
    /// Получить текущую комнату
    /// </summary>
    public RoomData GetCurrentRoom() => _currentRoom;

    /// <summary>
    /// Проверить доступен ли переход
    /// </summary>
    public bool IsTransitionAvailable(string buttonName)
    {
        if (_currentRoom == null) return false;

        foreach (var transition in _currentRoom.Transitions)
        {
            if (transition.ButtonName == buttonName)
            {
                if (!transition.RequiresItem) return true;
                // Здесь можно добавить проверку инвентаря
                // return InventoryManager.Instance.HasItem(transition.RequiredItemId);
                return true; // Заглушка
            }
        }
        return false;
    }

    // === Приватные методы ===

    private void LoadAllRooms()
    {
        var rooms = Resources.LoadAll<RoomData>("Rooms");
        foreach (var room in rooms)
        {
            if (!_roomCache.ContainsKey(room.RoomId))
                _roomCache[room.RoomId] = room;
        }
        Debug.Log($"RoomManager: Загружено {rooms.Length} комнат");
    }

    private void HandleScreenChanged(GameScreen screen, VisualElement screenRoot)
    {
        // Инициализация UI только для экрана комнат
        _roomScreenRoot = screenRoot;
    }

    // ? ИСПРАВЛЕНО: корутина переименована чтобы избежать конфликта имён
    private IEnumerator EnterRoomDelayedCoroutine(string roomId, float delay)
    {
        yield return new WaitForSeconds(delay);
        EnterRoom(roomId);
    }

    private IEnumerator ChangeRoomCoroutine(RoomData newRoom)
    {
        _isTransitioning = true;

        RoomData previousRoom = _currentRoom;

        // Событие начала перехода
        OnRoomChanged?.Invoke(previousRoom, newRoom);

        // Затемнение (если есть UIManager)
        if (_useTransitionAnimation && _uiManager != null)
        {
            _uiManager.StartLoading();
            yield return new WaitForSeconds(_transitionDuration / 2);
        }

        // Смена данных
        _currentRoom = newRoom;

        // Обновление UI
        UpdateRoomUI(newRoom);

        // Задержка входа
        if (newRoom.EnterDelay > 0)
            yield return new WaitForSeconds(newRoom.EnterDelay);

        // Затемнение (конец)
        if (_useTransitionAnimation && _uiManager != null)
        {
            yield return new WaitForSeconds(_transitionDuration / 2);
            _uiManager.EndLoading();
        }

        // Событие завершения
        OnRoomEntered?.Invoke(newRoom);

        _isTransitioning = false;

        Debug.Log($"RoomManager: Переход в комнату '{newRoom.RoomName}' завершен");
    }

    private void UpdateRoomUI(RoomData room)
    {
        // Обновление фона через UIManager или напрямую
        if (_uiManager != null)
        {
            var screenElement = _uiManager.GetCurrentScreenElement();
            if (screenElement != null)
            {
                var background = screenElement.Q<VisualElement>("RoomBackground");
                if (background != null && room.BackgroundSprite != null)
                {
                    background.style.backgroundImage = new StyleBackground(room.BackgroundSprite);
                }
            }
        }

        // Обновление названия комнаты
        UpdateRoomName(room.RoomName);

        // Настройка кнопок переходов
        SetupTransitionButtons(room.Transitions);

        // Музыка (опционально)
        if (room.RoomMusic != null)
        {
            // AudioManager.Instance.PlayMusic(room.RoomMusic);
        }
    }

    private void UpdateRoomName(string roomName)
    {
        if (_uiManager != null)
        {
            var screenElement = _uiManager.GetCurrentScreenElement();
            if (screenElement != null)
            {
                var nameLabel = screenElement.Q<Label>("RoomNameLabel");
                if (nameLabel != null)
                    nameLabel.text = roomName;
            }
        }
    }

    private void SetupTransitionButtons(RoomTransitionData[] transitions)
    {
        if (_uiManager == null) return;

        var screenElement = _uiManager.GetCurrentScreenElement();
        if (screenElement == null) return;

        // Сначала скрываем все кнопки переходов
        var allButtons = screenElement.Query<Button>(className: "room-transition-btn").ToList();
        foreach (var btn in allButtons)
        {
            btn.style.display = DisplayStyle.None;
        }

        // Показываем только доступные переходы
        foreach (var transition in transitions)
        {
            var button = screenElement.Q<Button>(transition.ButtonName);
            if (button != null)
            {
                button.style.display = DisplayStyle.Flex;

                // Обновляем текст кнопки
                if (!string.IsNullOrEmpty(transition.ButtonText))
                {
                    var label = button.Q<Label>();
                    if (label != null)
                        label.text = transition.ButtonText;
                }

                // Проверка доступности
                bool isLocked = transition.RequiresItem; // Здесь проверка инвентаря
                button.SetEnabled(!isLocked);

                // Подписка на клик (если ещё не подписана)
                button.clicked -= () => HandleTransitionClick(transition);
                button.clicked += () => HandleTransitionClick(transition);
            }
        }
    }

    private void HandleTransitionClick(RoomTransitionData transition)
    {
        OnTransitionClicked?.Invoke(transition.TargetRoomId);

        if (transition.RequiresItem)
        {
            // Проверка предмета (заглушка)
            // if (!InventoryManager.Instance.HasItem(transition.RequiredItemId))
            // {
            //     ShowLockedMessage(transition.LockedMessage);
            //     return;
            // }
        }

        EnterRoom(transition.TargetRoomId);
    }

    private void ShowLockedMessage(string message)
    {
        if (_dialogueManager != null)
        {
            // Можно показать сообщение через DialogueSystem
            // _dialogueManager.ShowSystemMessage(message);
        }
        else
        {
            Debug.Log($"[Заперто] {message}");
        }
    }
}