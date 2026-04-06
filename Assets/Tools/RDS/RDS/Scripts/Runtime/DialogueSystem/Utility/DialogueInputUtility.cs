using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// ������� ��� ���������������� ������������ ����� ����������� �������.
/// ������������: ���� (���), ������, ����������, ���, �������.
/// </summary>
public static class DialogueInputUtility
{
    // ���������
    public static float ScrollDebounceMs = 250f;

    // ���������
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
    /// ���������� ��� ������������ ������������� �����.
    /// </summary>
    public static void SetInputEnabled(bool enabled)
    {
        _isInputEnabled = enabled;
    }

    /// <summary>
    /// ��������� �������� �����. �������� � Update �����������.
    /// ���������� true, ���� ������������ ���� ��� �����������.
    /// </summary>
    public static bool CheckAdvanceInput()
    {
        if (!_isInputEnabled) return false;

        // 1. ����������: Space (����������), Right Arrow (�������)
        if (WasKeyboardAdvancePressed())
            return true;

        if (WasGamepadAdvancePressed())
            return true;

        // 3. ������: �������� ���� (� ���������)
        if (Mouse.current != null && Mouse.current.scroll.ReadValue().y < -0.1f)
        {
            if (Time.time * 1000f - _lastScrollTime > ScrollDebounceMs)
            {
                _lastScrollTime = Time.time * 1000f;
                return true;
            }
        }

        // 4. ���: ������� �� ������ (Mobile)
        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            return true;

        if (WasPrimaryPointerReleasedThisFrame())
        {
            // ���� ������ �� ��� UI (��� ��������� ��������)
            if (!IsPointerOverUI())
                return true;
        }

        return false;
    }

    /// <summary>
    /// ����� ������� ������� (��������, ��� ����� �����)
    /// </summary>
    public static void ResetScrollDebounce()
    {
        _lastScrollTime = 0f;
    }

    private static bool WasKeyboardAdvancePressed()
    {
        if (Keyboard.current == null)
        {
            return false;
        }

        return Keyboard.current.spaceKey.wasReleasedThisFrame ||
               Keyboard.current.rightArrowKey.wasPressedThisFrame;
    }

    private static bool WasGamepadAdvancePressed()
    {
        if (Gamepad.current == null)
        {
            return false;
        }

        return Gamepad.current.buttonSouth.wasPressedThisFrame ||
               Gamepad.current.buttonEast.wasPressedThisFrame ||
               Gamepad.current.startButton.wasPressedThisFrame;
    }

    private static bool WasPrimaryPointerReleasedThisFrame()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame)
        {
            return true;
        }

        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasReleasedThisFrame)
        {
            return true;
        }

        return false;
    }
}
