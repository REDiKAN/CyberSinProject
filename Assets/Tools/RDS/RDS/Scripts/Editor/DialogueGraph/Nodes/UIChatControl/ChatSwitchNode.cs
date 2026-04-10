using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;
using UnityEngine;
using System;
using System.Collections.Generic;

public class ChatSwitchNode : BaseNode
{
    public enum ChatMode
    {
        Chat = 0,      // Режим чата (мессенджер)
        Novell = 1     // Режим новеллы
    }

    public ChatMode TargetChatMode = ChatMode.Chat;
    public DropdownField chatModeDropdown;

    private static readonly List<string> ChatModeOptions = new List<string>
    {
        "📱 Chat (Мессенджер)",
        "📖 Novell (Визуальная новелла)"
    };

    public override void Initialize(Vector2 position)
    {
        base.Initialize(position);
        title = "Chat Switch";

        // Input port
        var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Single, typeof(float));
        inputPort.portName = "Input";
        inputContainer.Add(inputPort);

        // Output port
        var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
        outputPort.portName = "Output";
        outputContainer.Add(outputPort);

        chatModeDropdown = new DropdownField("Display Mode", ChatModeOptions, 0);
        chatModeDropdown.RegisterValueChangedCallback(evt =>
        {
            // Конвертируем индекс dropdown в enum
            int selectedIndex = ChatModeOptions.IndexOf(evt.newValue);
            if (selectedIndex >= 0 && selectedIndex <= 1)
            {
                TargetChatMode = (ChatMode)selectedIndex;
            }
        });
        mainContainer.Add(chatModeDropdown);

        var infoLabel = new Label("Переключает режим отображения диалога")
        {
            style =
            {
                fontSize = 9,
                color = Color.gray,
                marginTop = 5
            }
        };
        mainContainer.Add(infoLabel);

        var delayLabel = new Label("⏱ Задержка перехода: 3.0 сек (фикс.)")
        {
            style = {
        fontSize = 9,
        color = new Color(0.7f, 0.85f, 1f),
        unityFontStyleAndWeight = FontStyle.Italic,
        marginTop = 5,
        marginBottom = 5
    }
        };
        mainContainer.Add(delayLabel);

        RefreshExpandedState();
        RefreshPorts();
    }

    // === ИЗМЕНЕНО: Сериализация ===
    [System.Serializable]
    private class ChatSwitchNodeSerializedData
    {
        public int TargetChatMode;
    }

    public override string SerializeNodeData()
    {
        var data = new ChatSwitchNodeSerializedData
        {
            TargetChatMode = (int)TargetChatMode
        };
        return JsonUtility.ToJson(data);
    }

    public override void DeserializeNodeData(string jsonData)
    {
        if (string.IsNullOrEmpty(jsonData)) return;

        var data = JsonUtility.FromJson<ChatSwitchNodeSerializedData>(jsonData);

        // Валидация диапазона
        TargetChatMode = (ChatMode)Mathf.Clamp(data.TargetChatMode, 0, 1);

        // Обновление UI
        if (chatModeDropdown != null)
        {
            chatModeDropdown.SetValueWithoutNotify(ChatModeOptions[(int)TargetChatMode]);
        }
    }

    public int GetTargetChatIndex()
    {
        return (int)TargetChatMode;
    }
}