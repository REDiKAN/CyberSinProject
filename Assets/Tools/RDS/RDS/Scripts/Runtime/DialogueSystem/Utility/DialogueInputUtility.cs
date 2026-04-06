using UnityEngine;

/// <summary>
/// Утилита для унифицированного отслеживания ввода продвижения диалога.
/// Поддерживает: Мышь (фон), Скролл, Клавиатуру, Тач, Геймпад.
/// </summary>
public static class DialogueInputUtility
{
    // Настройки
    public static float ScrollDebounceMs = 250f;

    // Состояние
    private static float _lastScrollTime = 0f;
    private static bool _isInputEnabled = false;

    private static bool IsPointerOverUI()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null)
        {
            return UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
        }
        return false;
    }

    /// <summary>
    /// Активирует или деактивирует прослушивание ввода.
    /// </summary>
    public static void SetInputEnabled(bool enabled)
    {
        _isInputEnabled = enabled;
    }

    /// <summary>
    /// Проверяет триггеры ввода. Вызывать в Update контроллера.
    /// Возвращает true, если зафиксирован ввод для продвижения.
    /// </summary>
    public static bool CheckAdvanceInput()
    {
        if (!_isInputEnabled) return false;

        // 1. Клавиатура: Space (Отпускание), Right Arrow (Нажатие)
        if (Input.GetKeyUp(KeyCode.Space) || Input.GetKeyDown(KeyCode.RightArrow))
            return true;

        if (Input.GetButtonDown("Submit") || // Обычно A/Cross
            Input.GetKeyDown(KeyCode.Joystick1Button0) || // A
            Input.GetKeyDown(KeyCode.Joystick1Button1))   // B
            return true;

        // 3. Скролл: Колесико вниз (с дебаунсом)
        if (Input.mouseScrollDelta.y < -0.1f)
        {
            if (Time.time * 1000f - _lastScrollTime > ScrollDebounceMs)
            {
                _lastScrollTime = Time.time * 1000f;
                return true;
            }
        }

        // 4. Тач: Касание по экрану (Mobile)
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            return true;

        if (Input.GetMouseButtonUp(0))
        {
            // Если курсор не над UI (для смешанных проектов)
            if (!IsPointerOverUI())
                return true;
        }

        return false;
    }

    /// <summary>
    /// Сброс таймера скролла (например, при смене сцены)
    /// </summary>
    public static void ResetScrollDebounce()
    {
        _lastScrollTime = 0f;
    }
}