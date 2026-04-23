using System.Collections.Generic;
using UnityEngine;
using CustomLogger; // 1. Добавили namespace логгера

/// <summary>
/// Менеджер для управления состоянием сцены в Unity.
/// </summary>
public class SceneStateManager : MonoBehaviour
{
    [Header("Настройки фона")]
    [SerializeField] private List<Sprite> _backgrounds;
    private int _currentBackgroundIndex;

    [Header("Данные персонажей")]
    [SerializeField] private List<CharacterData> _characters;

    [Header("Данные элементов интерфейса")]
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

    private void Awake()
    {
        if (_backgrounds == null) _backgrounds = new List<Sprite>();
        if (_characters == null) _characters = new List<CharacterData>();
        if (_uiElements == null) _uiElements = new List<UIElementData>();

        CUL.SLog("SceneStateManager: Инициализация списков завершена.", this);
    }

    /// <summary>
    /// Устанавливает индекс фона на сцене.
    /// </summary>
    /// <param name="index">Индекс фона в списке.</param>
    public void SetBackground(int index)
    {
        if (index < 0 || index >= _backgrounds.Count)
        {
            // Используем CUL.Warn с контекстом объекта для быстрой навигации
            CUL.Warn($"Попытка установить некорректный индекс фона: {index}. Всего фонов: {_backgrounds.Count}", this);
            return;
        }

        _currentBackgroundIndex = index;
        CUL.Log($"Фон успешно изменен на индекс: {index} (Sprite: {_backgrounds[index].name})", this);
    }

    public Sprite GetCurrentBackground()
    {
        if (_currentBackgroundIndex < 0 || _currentBackgroundIndex >= _backgrounds.Count)
        {
            CUL.SLog("Запрос фона: текущий индекс вне диапазона или список пуст.", this);
            return null;
        }
        return _backgrounds[_currentBackgroundIndex];
    }

    /// <summary>
    /// Обновляет или добавляет позицию персонажа.
    /// </summary>
    public void SetCharacterPosition(string id, Vector3 position)
    {
        if (string.IsNullOrEmpty(id))
        {
            CUL.Error("Попытка установить позицию персонажа с пустым ID!", this);
            return;
        }

        var character = _characters.Find(c => c.Id == id);

        if (character != null)
        {
            character.Position = position;
            // SLog отлично подходит для частых обновлений, чтобы не спамить в консоль
            CUL.SLog($"Обновлена позиция персонажа {id}: {position}", this);
        }
        else
        {
            _characters.Add(new CharacterData { Id = id, Position = position });
            CUL.Log($"Добавлен новый персонаж в стейт: {id} на позицию {position}", this);
        }
    }

    public List<CharacterData> GetAllCharacters() 
    { 
        return new List<CharacterData>(_characters); 
    }

    /// <summary>
    /// Обновляет данные элемента интерфейса.
    /// </summary>
    public void SetUIElementPosition(string type, Vector2 position)
    {
        var element = _uiElements.Find(e => e.ElementType == type);

        if (element != null)
        {
            element.AnchoredPosition = position;
            CUL.SLog($"UI элемент {type} перемещен на {position}", this);
        }
        else
        {
            _uiElements.Add(new UIElementData { ElementType = type, AnchoredPosition = position, IsActive = true });
            CUL.Log($"Зарегистрирован новый UI элемент: {type}", this);
        }
    }

    public UIElementData GetUIElement(string type) 
    { 
        return _uiElements.Find(e => e.ElementType == type); 
    }

    /// <summary>
    /// Полная очистка данных сцены.
    /// </summary>
    public void ClearSceneData()
    {
        int charCount = _characters.Count;
        int uiCount = _uiElements.Count;

        _characters.Clear();
        _uiElements.Clear();
        _currentBackgroundIndex = 0;

        // Используем Success, так как это важное завершенное действие
        CUL.Success($"Данные сцены успешно очищены. Удалено персонажей: {charCount}, UI элементов: {uiCount}", this);
    }
}