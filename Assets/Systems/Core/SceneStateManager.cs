using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Сущность для управления состоянием сцены в Unity.
/// </summary>
public class SceneStateManager : MonoBehaviour
{
    [Header("Настройки фона")]
    [SerializeField] private List<Sprite> _backgrounds;
    private int _currentBackgroundIndex;

    [Header("Данные персонажей")]
    [SerializeField] private List<CharacterData> _characters;

    [Header("Данные интерфейса")]
    [SerializeField] private List<UIElementData> _uiElements;

    /// <summary>
    /// Данные о персонаже на сцене.
    /// </summary>
    [System.Serializable]
    public class CharacterData
    {
        public string Id;
        public Vector3 Position;
        public GameObject Instance;
    }

    /// <summary>
    /// Данные элемента интерфейса.
    /// </summary>
    [System.Serializable]
    public class UIElementData
    {
        public string ElementType;
        public Vector2 AnchoredPosition;
        public bool IsActive;
    }

    /// <summary>
    /// Инициализация коллекций при старте.
    /// </summary>
    private void Awake()
    {
        if (_backgrounds == null) _backgrounds = new List<Sprite>();
        if (_characters == null) _characters = new List<CharacterData>();
        if (_uiElements == null) _uiElements = new List<UIElementData>();
    }

    /// <summary>
    /// Установить задний фон по индексу.
    /// </summary>
    /// <param name="index">Индекс фона в списке.</param>
    public void SetBackground(int index)
    {
        if (index < 0 || index >= _backgrounds.Count)
        {
            Debug.LogWarning("Индекс фона выходит за пределы диапазона.");
            return;
        }
        _currentBackgroundIndex = index;
        // Логика применения спрайта к Renderer/Image должна быть вызвана здесь или через событие
    }

    /// <summary>
    /// Получить текущий спрайт фона.
    /// </summary>
    /// <returns>Спрайт фона.</returns>
    public Sprite GetCurrentBackground()
    {
        if (_currentBackgroundIndex < 0 || _currentBackgroundIndex >= _backgrounds.Count)
            return null;
        return _backgrounds[_currentBackgroundIndex];
    }

    /// <summary>
    /// Добавить или обновить данные персонажа.
    /// </summary>
    /// <param name="id">Уникальный идентификатор персонажа.</param>
    /// <param name="position">Позиция в мире.</param>
    public void SetCharacterPosition(string id, Vector3 position)
    {
        var character = _characters.Find(c => c.Id == id);

        if (character != null) character.Position = position;
        else _characters.Add(new CharacterData { Id = id, Position = position });
    }

    /// <summary>
    /// Получить данные всех персонажей.
    /// </summary>
    /// <returns>Список данных персонажей.</returns>
    public List<CharacterData> GetAllCharacters() { return new List<CharacterData>(_characters); }

    /// <summary>
    /// Установить позицию элемента интерфейса.
    /// </summary>
    /// <param name="type">Тип элемента (например, "Status").</param>
    /// <param name="position">Позиция в anchored coordinates.</param>
    public void SetUIElementPosition(string type, Vector2 position)
    {
        var element = _uiElements.Find(e => e.ElementType == type);

        if (element != null) element.AnchoredPosition = position;
        else _uiElements.Add(new UIElementData { ElementType = type, AnchoredPosition = position, IsActive = true });
    }

    /// <summary>
    /// Получить данные элемента интерфейса по типу.
    /// </summary>
    /// <param name="type">Тип элемента.</param>
    /// <returns>Данные элемента или null.</returns>
    public UIElementData GetUIElement(string type) { return _uiElements.Find(e => e.ElementType == type); }

    /// <summary>
    /// Очистить все данные сцены.
    /// </summary>
    public void ClearSceneData()
    {
        _characters.Clear();
        _uiElements.Clear();
        _currentBackgroundIndex = 0;
    }
}