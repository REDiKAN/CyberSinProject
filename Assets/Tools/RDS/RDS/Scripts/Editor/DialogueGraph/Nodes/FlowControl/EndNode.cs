using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Узел завершения диалога.
/// Позволяет указать следующий диалог для последовательного запуска.
/// </summary>
public class EndNode : BaseNode
{
    public DialogueContainer NextDialogueAsset { get; set; }
    public bool ShouldEndDialogue = true;
    public string DialogueEndName = "";

    private ObjectField nextDialogueField;
    private Toggle endDialogueToggle;
    private TextField dialogueEndNameField;

    public override void Initialize(Vector2 position)
    {
        base.Initialize(position);
        title = "End Node";

        // Input port
        var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(float));
        inputPort.portName = "Input";
        inputContainer.Add(inputPort);

        // Toggle для завершения диалога
        endDialogueToggle = new Toggle("End Dialogue")
        {
            value = ShouldEndDialogue,
            tooltip = "When enabled, the dialogue will end and a message will be printed to console"
        };
        endDialogueToggle.RegisterValueChangedCallback(evt => ShouldEndDialogue = evt.newValue);
        mainContainer.Add(endDialogueToggle);

        // Поле для названия конца диалога
        dialogueEndNameField = new TextField("Dialogue End Name")
        {
            value = DialogueEndName,
            tooltip = "Enter a name/title for this dialogue ending"
        };
        dialogueEndNameField.RegisterValueChangedCallback(evt => DialogueEndName = evt.newValue);
        mainContainer.Add(dialogueEndNameField);

        // ObjectField для drag-and-drop следующего диалога
        nextDialogueField = new ObjectField("Next Dialogue")
        {
            objectType = typeof(DialogueContainer)
        };
        nextDialogueField.RegisterValueChangedCallback(evt =>
        {
            NextDialogueAsset = evt.newValue as DialogueContainer;
        });
        mainContainer.Add(nextDialogueField);

        RefreshExpandedState();
        RefreshPorts();
        // styleSheets.Add(RdsEditorAssetLoader.LoadStyleSheet("EndNode")); // Раскомментируйте, если есть стили
    }

    /// <summary>
    /// Получает адрес следующего диалога для сохранения.
    /// ИСПРАВЛЕНИЕ: Теперь поддерживает любые папки, а не только Resources.
    /// </summary>
    public string GetNextDialoguePath()
    {
        if (NextDialogueAsset == null) return string.Empty;

        string assetPath = AssetDatabase.GetAssetPath(NextDialogueAsset);
        if (string.IsNullOrEmpty(assetPath)) return string.Empty;

        // 1. Пробуем получить Legacy Address (для Addressables/RDS загрузчика)
        // Это обеспечит работу в Runtime, если файл в правильной папке.
        string legacyAddress = ProjectAddressablesSetup.GetLegacyAddress(assetPath);
        if (!string.IsNullOrEmpty(legacyAddress))
        {
            return legacyAddress;
        }

        // 2. Fallback: Если файл не в legacy-папках, сохраняем путь от "Assets/".
        // Это гарантирует, что ссылка сохранится в редакторе, даже если файл лежит где угодно.
        if (assetPath.StartsWith("Assets/"))
        {
            string relative = assetPath.Substring(7); // Убираем "Assets/"
            if (relative.EndsWith(".asset")) relative = relative.Substring(0, relative.Length - 6);

            Debug.LogWarning($"[EndNode] Asset '{NextDialogueAsset.name}' не найден в LegacyRoots. Сохранен путь: {relative}. (Может не работать в Runtime без Addressables)");
            return relative;
        }

        return string.Empty;
    }

    /// <summary>
    /// Восстанавливает ссылку на ассет при загрузке графа из сохраненного пути.
    /// </summary>
    public void SetNextDialogueFromPath(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            NextDialogueAsset = null;
            nextDialogueField?.SetValueWithoutNotify(null);
            return;
        }

        // 1. Пробуем загрузить через Legacy System (Addressables)
        NextDialogueAsset = ProjectAddressablesSetup.LoadByLegacyAddress<DialogueContainer>(path);
        if (NextDialogueAsset != null)
        {
            UpdateUIFromData();
            return;
        }

        // 2. Fallback: Пробуем загрузить напрямую через AssetDatabase
        string fullPath = $"Assets/{path}.asset";
        NextDialogueAsset = AssetDatabase.LoadAssetAtPath<DialogueContainer>(fullPath);

        if (NextDialogueAsset == null)
        {
            // Попытка без явного .asset (если путь уже с расширением)
            fullPath = $"Assets/{path}";
            NextDialogueAsset = AssetDatabase.LoadAssetAtPath<DialogueContainer>(fullPath);
        }

        if (NextDialogueAsset == null)
        {
            Debug.LogWarning($"[EndNode] Не удалось восстановить ссылку на диалог по пути: {path}");
        }

        UpdateUIFromData();
    }

    public void UpdateUIFromData()
    {
        if (endDialogueToggle != null) endDialogueToggle.SetValueWithoutNotify(ShouldEndDialogue);
        if (dialogueEndNameField != null) dialogueEndNameField.SetValueWithoutNotify(DialogueEndName);
        if (nextDialogueField != null) nextDialogueField.SetValueWithoutNotify(NextDialogueAsset);
    }

    [Serializable]
    private class EndNodeSerializedData
    {
        public string NextDialoguePath;
        public bool ShouldEndDialogue;
        public string DialogueEndName;
    }

    public override string SerializeNodeData()
    {
        var data = new EndNodeSerializedData
        {
            NextDialoguePath = GetNextDialoguePath(),
            ShouldEndDialogue = ShouldEndDialogue,
            DialogueEndName = DialogueEndName
        };
        return JsonUtility.ToJson(data);
    }

    public override void DeserializeNodeData(string jsonData)
    {
        if (string.IsNullOrEmpty(jsonData)) return;
        var data = JsonUtility.FromJson<EndNodeSerializedData>(jsonData);
        SetNextDialogueFromPath(data.NextDialoguePath);
        ShouldEndDialogue = data.ShouldEndDialogue;
        DialogueEndName = data.DialogueEndName ?? "";
        UpdateUIFromData();
    }
}