using DialogueSystem.Editor.UI;
using UnityEngine.UIElements;
using UnityEngine;

/// <summary>
/// ���������� UI ��� ������ ������
/// �������� � ������ � RoomManager
/// </summary>
public class RoomUIController : MonoBehaviour
{
    public static RoomUIController Instance { get; private set; }

    [SerializeField] private UIManager _uiManager;
    [SerializeField] private RoomManager _roomManager;

    private VisualElement _root;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        if (_uiManager == null)
            _uiManager = FindFirstObjectByType<UIManager>();

        if (_roomManager == null)
            _roomManager = FindFirstObjectByType<RoomManager>();

        if (_uiManager != null)
            _uiManager.OnScreenChanged += HandleScreenChanged;
    }

    private void HandleScreenChanged(GameScreen screen, VisualElement screenRoot)
    {
        // ������������� UI ��� ������������ �� ����� � ���������
        _root = screenRoot;
        SetupUI();
    }

    private void SetupUI()
    {
        if (_root == null) return;

        // ��������� ������ ����� UIInteractionManager
        // ������ ������ ���� ������� � ������������ � RoomTransitionData.ButtonName
    }

    private void OnDestroy()
    {
        if (_uiManager != null)
            _uiManager.OnScreenChanged -= HandleScreenChanged;
    }
}
