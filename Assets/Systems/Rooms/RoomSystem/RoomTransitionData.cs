using UnityEngine;
using System;

/// <summary>
/// Данные перехода между комнатами
/// </summary>
[Serializable]
public class RoomTransitionData
{
    [Tooltip("ID комнаты, в которую ведёт переход")]
    public string TargetRoomId;

    [Tooltip("Название кнопки в UXML (например: Btn_Door_1)")]
    public string ButtonName;

    [Tooltip("Текст на кнопке (опционально)")]
    public string ButtonText;

    [Tooltip("Требуется ли ключ/предмет для перехода")]
    public bool RequiresItem;

    [Tooltip("ID требуемого предмета")]
    public string RequiredItemId;

    [Tooltip("Сообщение если предмет отсутствует")]
    public string LockedMessage = "Заперто";
}