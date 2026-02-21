using UnityEngine.UIElements;
using UnityEngine;

/// <summary>
/// Контроллер UI для экрана комнат
/// Работает в связке с RoomManager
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
            _uiManager = FindObjectOfType<UIManager>();

        if (_roomManager == null)
            _roomManager = FindObjectOfType<RoomManager>();

        if (_uiManager != null)
            _uiManager.OnScreenChanged += HandleScreenChanged;
    }

    private void HandleScreenChanged(GameScreen screen, VisualElement screenRoot)
    {
        // Инициализация UI при переключении на экран с комнатами
        _root = screenRoot;
        SetupUI();
    }

    private void SetupUI()
    {
        if (_root == null) return;

        // Настройка кнопок через UIInteractionManager
        // Кнопки должны быть названы в соответствии с RoomTransitionData.ButtonName
    }

    private void OnDestroy()
    {
        if (_uiManager != null)
            _uiManager.OnScreenChanged -= HandleScreenChanged;
    }
}