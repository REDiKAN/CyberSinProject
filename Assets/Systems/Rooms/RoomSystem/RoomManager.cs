// Assets/Scripts/RoomSystem/RoomManager.cs
using UnityEngine;
using UnityEngine.UIElements;
using System;
using System.Collections;
using System.Collections.Generic;
using DialogueSystem.Editor.UI;
using CustomLogger;
using Systems.Core.Addressables; // Добавлено

/// <summary>
/// Менеджер управления игровыми комнатами.
/// Взаимодействует с UIManager и DialogueSystem.
/// </summary>
public class RoomManager : MonoBehaviour
{
    public static RoomManager Instance { get; private set; }

    [Header("Ссылки на сервисы")]
    [Tooltip("Ссылка на UIManager для отображения экранов")]
    [SerializeField] private UIManager _uiManager;

    [Tooltip("Ссылка на DialogueManager для работы с диалогами")]
    [SerializeField] private DialogueSystem.DialogueManager _dialogueManager;

    [Header("Настройки")]
    [Tooltip("Начальная комната при запуске игры")]
    [SerializeField] private string _startRoomId = "Corridor";

    [Tooltip("Использовать ли анимацию затемнения при переходе")]
    [SerializeField] private bool _useTransitionAnimation = true;

    [Tooltip("Время затухания анимации (сек)")]
    [SerializeField] private float _transitionDuration = 1.0f;

    // === События ===
    public event Action<RoomData> OnRoomEntered;
    public event Action<RoomData, RoomData> OnRoomChanged;
    public event Action<string> OnTransitionClicked;

    // === Состояние системы ===
    private RoomData _currentRoom;
    private Dictionary<string, RoomData> _roomCache = new Dictionary<string, RoomData>();
    private VisualElement _roomScreenRoot;
    private bool _isTransitioning = false;

    // === Инициализация ===
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            CUL.SLog("Экземпляр RoomManager создан и помещен в DontDestroyOnLoad", this);
        }
        else if (Instance != this)
        {
            CUL.SLog("Найден дубликат RoomManager, уничтожение объекта", this);
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        StartCoroutine(InitializeAfterAssetsReady());

        if (_uiManager == null)
        {
            _uiManager = FindAnyObjectByType<UIManager>();
            if (_uiManager == null) CUL.LogWarning("UIManager не найден на сцене", this);
        }

        if (_dialogueManager == null)
        {
            _dialogueManager = FindAnyObjectByType<DialogueSystem.DialogueManager>();
        }

        if (_uiManager != null)
            _uiManager.OnScreenChanged += HandleScreenChanged;
    }

    private void OnDestroy()
    {
        if (_uiManager != null)
            _uiManager.OnScreenChanged -= HandleScreenChanged;
    }

    // === Публичное API ===

    /// <summary>
    /// Переход в комнату по её ID.
    /// </summary>
    public void EnterRoom(string roomId)
    {
        if (_isTransitioning)
        {
            CUL.LogWarning("Попытка входа в комнату отклонена: переход уже выполняется", this);
            return;
        }

        if (!_roomCache.TryGetValue(roomId, out RoomData roomData))
        {
            CUL.LogError($"Комната с ID '{roomId}' не найдена в кэше ресурсов!", this);
            return;
        }

        StartCoroutine(ChangeRoomCoroutine(roomData));
    }

    /// <summary>
    /// Вход в комнату с задержкой.
    /// </summary>
    public void EnterRoomDelayed(string roomId, float delay)
    {
        StartCoroutine(EnterRoomDelayedCoroutine(roomId, delay));
    }

    public RoomData GetCurrentRoom() => _currentRoom;

    public bool IsTransitionAvailable(string buttonName)
    {
        if (_currentRoom == null) return false;

        foreach (var transition in _currentRoom.Transitions)
        {
            if (transition.ButtonName == buttonName)
            {
                if (!transition.RequiresItem) return true;
                // Заглушка под инвентарь
                return true; 
            }
        }
        return false;
    }

    // === Внутренняя логика ===

    private void LoadAllRooms()
    {
        var rooms = ProjectAssetCache.Instance.GetAssetsOfType<RoomData>();
        int addedCount = 0;
        foreach (var room in rooms)
        {
            if (!_roomCache.ContainsKey(room.RoomId))
            {
                _roomCache[room.RoomId] = room;
                addedCount++;
            }
        }
        CUL.Log($"Загрузка комнат завершена. Всего в кэше: {_roomCache.Count} (Добавлено: {addedCount})", this);
    }

    private IEnumerator InitializeAfterAssetsReady()
    {
        yield return ProjectAssetCache.Instance.WaitUntilInitialized();
        LoadAllRooms();
        StartCoroutine(EnterRoomDelayedCoroutine(_startRoomId, 0.5f));
    }

    private void HandleScreenChanged(GameScreen screen, VisualElement screenRoot)
    {
        _roomScreenRoot = screenRoot;
        CUL.SLog($"Экран изменен на {screen}, корневой элемент обновлен", this);
    }

    private IEnumerator EnterRoomDelayedCoroutine(string roomId, float delay)
    {
        yield return new WaitForSeconds(delay);
        EnterRoom(roomId);
    }

    private IEnumerator ChangeRoomCoroutine(RoomData newRoom)
    {
        _isTransitioning = true;
        RoomData previousRoom = _currentRoom;

        CUL.Log($"Начат переход из '{(previousRoom != null ? previousRoom.RoomName : "None")}' в '{newRoom.RoomName}'", this);
        OnRoomChanged?.Invoke(previousRoom, newRoom);

        if (_useTransitionAnimation && _uiManager != null)
        {
            _uiManager.StartLoading();
            yield return new WaitForSeconds(_transitionDuration / 2);
        }

        _currentRoom = newRoom;
        UpdateRoomUI(newRoom);

        if (newRoom.EnterDelay > 0)
            yield return new WaitForSeconds(newRoom.EnterDelay);

        if (_useTransitionAnimation && _uiManager != null)
        {
            yield return new WaitForSeconds(_transitionDuration / 2);
            _uiManager.EndLoading();
        }

        OnRoomEntered?.Invoke(newRoom);
        _isTransitioning = false;

        CUL.Success($"Успешный вход в комнату: '{newRoom.RoomName}'", this);
    }

    private void UpdateRoomUI(RoomData room)
    {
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
                else if (background == null)
                {
                    CUL.LogWarning("Элемент 'RoomBackground' не найден в текущем UI экране", this);
                }
            }
        }

        UpdateRoomName(room.RoomName);
        SetupTransitionButtons(room.Transitions);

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

        var allButtons = screenElement.Query<Button>(className: "room-transition-btn").ToList();
        foreach (var btn in allButtons)
        {
            btn.style.display = DisplayStyle.None;
        }

        foreach (var transition in transitions)
        {
            var button = screenElement.Q<Button>(transition.ButtonName);
            if (button != null)
            {
                button.style.display = DisplayStyle.Flex;

                if (!string.IsNullOrEmpty(transition.ButtonText))
                {
                    var label = button.Q<Label>();
                    if (label != null) label.text = transition.ButtonText;
                }

                bool isLocked = transition.RequiresItem; 
                button.SetEnabled(!isLocked);

                button.clicked -= () => HandleTransitionClick(transition);
                button.clicked += () => HandleTransitionClick(transition);
            }
            else
            {
                CUL.LogWarning($"Кнопка с именем '{transition.ButtonName}' не найдена в разметке экрана для перехода", this);
            }
        }
    }

    private void HandleTransitionClick(RoomTransitionData transition)
    {
        CUL.Log($"Нажата кнопка перехода в комнату ID: {transition.TargetRoomId}", this);
        OnTransitionClicked?.Invoke(transition.TargetRoomId);

        if (transition.RequiresItem)
        {
            // Здесь будет проверка инвентаря
        }

        EnterRoom(transition.TargetRoomId);
    }

    private void ShowLockedMessage(string message)
    {
        if (_dialogueManager != null)
        {
            // Вызов через диалоговую систему
        }
        else
        {
            CUL.Log($"[Заблокировано] {message}", this);
        }
    }
}