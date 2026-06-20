#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace DialogueSystem.Editor
{
    public class EndNode : BaseNode
    {
        public DialogueContainer NextDialogueAsset { get; set; }
        public bool ShouldEndDialogue = true;
        public string DialogueEndName = "";

        private ObjectField nextDialogueField;
        private Toggle endDialogueToggle;
        private TextField dialogueEndNameField;
        private Label _warningIcon;

        public void SyncFromUI() => NextDialogueAsset = nextDialogueField?.value as DialogueContainer ?? NextDialogueAsset;

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "End Node";

            var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Multi, typeof(float));
            inputPort.portName = "Input";
            inputContainer.Add(inputPort);

            endDialogueToggle = new Toggle("End Dialogue")
            {
                value = ShouldEndDialogue,
                tooltip = "When enabled, the dialogue will end and a message will be printed to console"
            };
            endDialogueToggle.RegisterValueChangedCallback(evt =>
            {
                ShouldEndDialogue = evt.newValue;
                UpdateValidationState();
            });
            mainContainer.Add(endDialogueToggle);

            dialogueEndNameField = new TextField("Dialogue End Name")
            {
                value = DialogueEndName,
                tooltip = "Enter a name/title for this dialogue ending"
            };
            dialogueEndNameField.RegisterValueChangedCallback(evt => DialogueEndName = evt.newValue);
            mainContainer.Add(dialogueEndNameField);

            nextDialogueField = new ObjectField("Next Dialogue")
            {
                objectType = typeof(DialogueContainer)
            };
            nextDialogueField.RegisterValueChangedCallback(evt =>
            {
                NextDialogueAsset = evt.newValue as DialogueContainer;
                UpdateValidationState();
            });
            mainContainer.Add(nextDialogueField);

            _warningIcon = new Label("⚠️")
            {
                tooltip = "Next Dialogue is missing, but 'End Dialogue' is false. Dialogue will break.",
                style = { color = new Color(1f, 0.666f, 0f), fontSize = 14f, position = Position.Absolute, right = 30f, top = 2f }
            };
            titleContainer.Add(_warningIcon);

            RefreshExpandedState();
            RefreshPorts();
            UpdateValidationState();
        }

        public string GetNextDialoguePath()
        {
            if (NextDialogueAsset == null) return string.Empty;
            string assetPath = AssetDatabase.GetAssetPath(NextDialogueAsset);
            if (string.IsNullOrEmpty(assetPath)) return string.Empty;
            string legacyAddress = ProjectAddressablesSetup.GetLegacyAddress(assetPath);
            if (!string.IsNullOrEmpty(legacyAddress)) return legacyAddress;
            if (assetPath.StartsWith("Assets/"))
            {
                string relative = assetPath.Substring(7);
                if (relative.EndsWith(".asset")) relative = relative.Substring(0, relative.Length - 6);
                return relative;
            }
            return string.Empty;
        }

        public void SetNextDialogueFromPath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                NextDialogueAsset = null;
                nextDialogueField?.SetValueWithoutNotify(null);
                return;
            }
            NextDialogueAsset = ProjectAddressablesSetup.LoadByLegacyAddress<DialogueContainer>(path);
            if (NextDialogueAsset != null)
            {
                UpdateUIFromData();
                return;
            }
            string fullPath = $"Assets/{path}.asset";
            NextDialogueAsset = AssetDatabase.LoadAssetAtPath<DialogueContainer>(fullPath);
            if (NextDialogueAsset == null)
            {
                fullPath = $"Assets/{path}";
                NextDialogueAsset = AssetDatabase.LoadAssetAtPath<DialogueContainer>(fullPath);
            }
            UpdateUIFromData();
        }

        public void UpdateUIFromData()
        {
            if (endDialogueToggle != null) endDialogueToggle.SetValueWithoutNotify(ShouldEndDialogue);
            if (dialogueEndNameField != null) dialogueEndNameField.SetValueWithoutNotify(DialogueEndName);
            if (nextDialogueField != null) nextDialogueField.SetValueWithoutNotify(NextDialogueAsset);
            UpdateValidationState();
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
            UpdateValidationState();
        }

        private void UpdateValidationState()
        {
            if (!ShouldEndDialogue && NextDialogueAsset == null)
            {
                AddToClassList("node-missing-next-dialogue");
                if (_warningIcon != null) _warningIcon.style.display = DisplayStyle.Flex;
            }
            else
            {
                RemoveFromClassList("node-missing-next-dialogue");
                if (_warningIcon != null) _warningIcon.style.display = DisplayStyle.None;
            }
        }
    }
}
#endif