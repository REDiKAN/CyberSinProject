using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;
using UnityEditor;
using UnityEngine;
using UnityEditor.Search;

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
        endDialogueToggle.RegisterValueChangedCallback(evt =>
        {
            ShouldEndDialogue = evt.newValue;
        });
        mainContainer.Add(endDialogueToggle);

        // ← НОВОЕ: Поле для названия конца диалога
        dialogueEndNameField = new TextField("Dialogue End Name")
        {
            value = DialogueEndName,
            tooltip = "Enter a name/title for this dialogue ending"
        };
        dialogueEndNameField.RegisterValueChangedCallback(evt =>
        {
            DialogueEndName = evt.newValue;
        });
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
        styleSheets.Add(RdsEditorAssetLoader.LoadStyleSheet("EndNode"));
    }

    [System.Serializable]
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
        var data = JsonUtility.FromJson<EndNodeSerializedData>(jsonData);
        SetNextDialogueFromPath(data.NextDialoguePath);
        ShouldEndDialogue = data.ShouldEndDialogue;
        DialogueEndName = data.DialogueEndName ?? "";

        UpdateUIFromData();
    }

    /// <summary>
    /// Получает путь к следующему диалогу в Resources (для .asset), или возвращает пустую строку, если файл не в Resources.
    /// </summary>
    public string GetNextDialoguePath()
    {
        if (NextDialogueAsset == null)
            return string.Empty;

        string assetPath = AssetDatabase.GetAssetPath(NextDialogueAsset);
        if (string.IsNullOrEmpty(assetPath))
            return string.Empty;

        // Проверяем, что файл находится в папке Assets/Resources/
        if (!assetPath.StartsWith("Assets/Resources/"))
        {
            Debug.LogWarning($"Dialogue asset '{NextDialogueAsset.name}' has no legacy address and will not be loadable by the runtime asset cache.", NextDialogueAsset);
            return string.Empty;
        }

        // Убираем "Assets/Resources/" и расширение ".asset"
        string relativePath = assetPath.Substring("Assets/Resources/".Length);
        if (relativePath.EndsWith(".asset"))
            relativePath = relativePath.Substring(0, relativePath.Length - 6);

        return relativePath;
    }

    /// <summary>
    /// Устанавливает следующий диалог по пути (восстанавливает ссылку при загрузке)
    /// </summary>
    public void SetNextDialogueFromPath(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            NextDialogueAsset = null;
            nextDialogueField?.SetValueWithoutNotify(null);
            return;
        }

        // Пытаемся загрузить из Resources
        var asset = RdsEditorAssetLoader.LoadDialogue(path);
        if (asset != null)
        {
            NextDialogueAsset = asset;
            nextDialogueField?.SetValueWithoutNotify(asset);
            return;
        }

        // Пытаемся загрузить через AssetDatabase (для редактора)
        string fullPath = $"Assets/Resources/{path}.asset";
        var assetAtPath = AssetDatabase.LoadAssetAtPath<DialogueContainer>(fullPath);
        if (assetAtPath != null)
        {
            NextDialogueAsset = assetAtPath;
            nextDialogueField?.SetValueWithoutNotify(assetAtPath);
        }
        else
        {
            NextDialogueAsset = null;
            nextDialogueField?.SetValueWithoutNotify(null);
            Debug.LogWarning($"Could not restore DialogueContainer for path: {path}");
        }
    }

    public void UpdateUIFromData()
    {
        if (endDialogueToggle != null)
            endDialogueToggle.SetValueWithoutNotify(ShouldEndDialogue);

        if (dialogueEndNameField != null)
            dialogueEndNameField.SetValueWithoutNotify(DialogueEndName);

        if (nextDialogueField != null)
            nextDialogueField.SetValueWithoutNotify(NextDialogueAsset);
    }
}
