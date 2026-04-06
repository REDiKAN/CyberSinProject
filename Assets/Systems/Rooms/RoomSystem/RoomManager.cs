// Assets/Scripts/RoomSystem/RoomManager.cs
using UnityEngine;
using UnityEngine.UIElements;
using System;
using System.Collections;
using System.Collections.Generic;
using DialogueSystem.Editor.UI;

/// <summary>
/// �������� �������� ������� ������
/// ������������� � UIManager � DialogueSystem
/// </summary>
public class RoomManager : MonoBehaviour
{
    public static RoomManager Instance { get; private set; }

    [Header("������ �� �������")]
    [Tooltip("������ �� UIManager ��� ������������ �������")]
    [SerializeField] private UIManager _uiManager;

    [Tooltip("������ �� DialogueManager ��� �������� � ��������")]
    [SerializeField] private DialogueSystem.DialogueManager _dialogueManager;

    [Header("���������")]
    [Tooltip("��������� ������� ��� ������� ����")]
    [SerializeField] private string _startRoomId = "Corridor";

    [Tooltip("������������ �������� �������� ����� ���������")]
    [SerializeField] private bool _useTransitionAnimation = true;

    [Tooltip("����� �������� �������� (���)")]
    [SerializeField] private float _transitionDuration = 1.0f;

    // === ������� ===
    public event Action<RoomData> OnRoomEntered;
    public event Action<RoomData, RoomData> OnRoomChanged;
    public event Action<string> OnTransitionClicked;

    // === ��������� ���� ===
    private RoomData _currentRoom;
    private Dictionary<string, RoomData> _roomCache = new Dictionary<string, RoomData>();
    private VisualElement _roomScreenRoot;
    private VisualElement _backgroundContainer;
    private bool _isTransitioning = false;

    // === ������������� ===
    private void Awake()
    {
        // ��������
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

        ProjectAssetCache.Instance.BeginInitialize();
    }

    private void Start()
    {
        StartCoroutine(InitializeAfterAssetsReady());

        // ��������� UIManager ���� �� ��������
        if (_uiManager == null)
            _uiManager = FindFirstObjectByType<UIManager>();

        if (_dialogueManager == null)
            _dialogueManager = FindFirstObjectByType<DialogueSystem.DialogueManager>();

        // �������� �� ������� UIManager
        if (_uiManager != null)
            _uiManager.OnScreenChanged += HandleScreenChanged;

    }

    private void OnDestroy()
    {
        if (_uiManager != null)
            _uiManager.OnScreenChanged -= HandleScreenChanged;
    }

    // === ��������� ������ ===

    /// <summary>
    /// ����� � ������� �� ID
    /// </summary>
    public void EnterRoom(string roomId)
    {
        if (_isTransitioning)
        {
            Debug.LogWarning("RoomManager: ������� ��� �����������");
            return;
        }

        if (!_roomCache.TryGetValue(roomId, out RoomData roomData))
        {
            Debug.LogError($"RoomManager: ������� '{roomId}' �� �������!");
            return;
        }

        StartCoroutine(ChangeRoomCoroutine(roomData));
    }

    /// <summary>
    /// ����� � ������� � ���������
    /// </summary>
    public void EnterRoomDelayed(string roomId, float delay)
    {
        // ? ����������: �������� �������� � ���������� ������
        StartCoroutine(EnterRoomDelayedCoroutine(roomId, delay));
    }

    /// <summary>
    /// �������� ������� �������
    /// </summary>
    public RoomData GetCurrentRoom() => _currentRoom;

    /// <summary>
    /// ��������� �������� �� �������
    /// </summary>
    public bool IsTransitionAvailable(string buttonName)
    {
        if (_currentRoom == null) return false;

        foreach (var transition in _currentRoom.Transitions)
        {
            if (transition.ButtonName == buttonName)
            {
                if (!transition.RequiresItem) return true;
                // ����� ����� �������� �������� ���������
                // return InventoryManager.Instance.HasItem(transition.RequiredItemId);
                return true; // ��������
            }
        }
        return false;
    }

    // === ��������� ������ ===

    private void LoadAllRooms()
    {
        var rooms = ProjectAssetCache.Instance.GetAssetsOfType<RoomData>();
        foreach (var room in rooms)
        {
            if (!_roomCache.ContainsKey(room.RoomId))
                _roomCache[room.RoomId] = room;
        }
        Debug.Log($"RoomManager: ��������� {rooms.Count} ������");
    }

    private IEnumerator InitializeAfterAssetsReady()
    {
        yield return ProjectAssetCache.Instance.WaitUntilInitialized();
        LoadAllRooms();
        StartCoroutine(EnterRoomDelayedCoroutine(_startRoomId, 0.5f));
    }

    private void HandleScreenChanged(GameScreen screen, VisualElement screenRoot)
    {
        // ������������� UI ������ ��� ������ ������
        _roomScreenRoot = screenRoot;
    }

    // ? ����������: �������� ������������� ����� �������� ��������� ���
    private IEnumerator EnterRoomDelayedCoroutine(string roomId, float delay)
    {
        yield return new WaitForSeconds(delay);
        EnterRoom(roomId);
    }

    private IEnumerator ChangeRoomCoroutine(RoomData newRoom)
    {
        _isTransitioning = true;

        RoomData previousRoom = _currentRoom;

        // ������� ������ ��������
        OnRoomChanged?.Invoke(previousRoom, newRoom);

        // ���������� (���� ���� UIManager)
        if (_useTransitionAnimation && _uiManager != null)
        {
            _uiManager.StartLoading();
            yield return new WaitForSeconds(_transitionDuration / 2);
        }

        // ����� ������
        _currentRoom = newRoom;

        // ���������� UI
        UpdateRoomUI(newRoom);

        // �������� �����
        if (newRoom.EnterDelay > 0)
            yield return new WaitForSeconds(newRoom.EnterDelay);

        // ���������� (�����)
        if (_useTransitionAnimation && _uiManager != null)
        {
            yield return new WaitForSeconds(_transitionDuration / 2);
            _uiManager.EndLoading();
        }

        // ������� ����������
        OnRoomEntered?.Invoke(newRoom);

        _isTransitioning = false;

        Debug.Log($"RoomManager: ������� � ������� '{newRoom.RoomName}' ��������");
    }

    private void UpdateRoomUI(RoomData room)
    {
        // ���������� ���� ����� UIManager ��� ��������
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

        // ���������� �������� �������
        UpdateRoomName(room.RoomName);

        // ��������� ������ ���������
        SetupTransitionButtons(room.Transitions);

        // ������ (�����������)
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

        // ������� �������� ��� ������ ���������
        var allButtons = screenElement.Query<Button>(className: "room-transition-btn").ToList();
        foreach (var btn in allButtons)
        {
            btn.style.display = DisplayStyle.None;
        }

        // ���������� ������ ��������� ��������
        foreach (var transition in transitions)
        {
            var button = screenElement.Q<Button>(transition.ButtonName);
            if (button != null)
            {
                button.style.display = DisplayStyle.Flex;

                // ��������� ����� ������
                if (!string.IsNullOrEmpty(transition.ButtonText))
                {
                    var label = button.Q<Label>();
                    if (label != null)
                        label.text = transition.ButtonText;
                }

                // �������� �����������
                bool isLocked = transition.RequiresItem; // ����� �������� ���������
                button.SetEnabled(!isLocked);

                // �������� �� ���� (���� ��� �� ���������)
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
            // �������� �������� (��������)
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
            // ����� �������� ��������� ����� DialogueSystem
            // _dialogueManager.ShowSystemMessage(message);
        }
        else
        {
            Debug.Log($"[�������] {message}");
        }
    }
}
