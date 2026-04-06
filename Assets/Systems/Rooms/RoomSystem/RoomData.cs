using UnityEngine;

/// <summary>
/// Данные комнаты (ScriptableObject)
/// Создаётся через Context Menu в Project Window
/// </summary>
[CreateAssetMenu(fileName = "NewRoom", menuName = "Room System/Room Data", order = 1)]
public class RoomData : ScriptableObject
{
    [Header("Основная информация")]
    [Tooltip("Уникальный идентификатор комнаты")]
    public string RoomId;

    [Tooltip("Отображаемое название комнаты")]
    public string RoomName;

    [Header("Визуальные элементы")]
    [Tooltip("Фон комнаты (Sprite)")]
    public Sprite BackgroundSprite;

    [Tooltip("Иконка комнаты для мини-карты")]
    public Sprite RoomIcon;

    [Header("Переходы")]
    [Tooltip("Список доступных переходов из этой комнаты")]
    public RoomTransitionData[] Transitions;

    [Header("Настройки")]
    [Tooltip("Воспроизводить музыку при входе в комнату")]
    public AudioClip RoomMusic;

    [Tooltip("Задержка перед показом комнаты (сек)")]
    public float EnterDelay = 0.5f;
}