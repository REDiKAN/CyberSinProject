#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using DialogueSystem;

namespace DialogueSystem.Editor
{
    public class CharacterModifyIntNode : BaseNode, ICharacterVariableNode
    {
        public CharacterData CharacterAsset { get; set; }
        public string SelectedVariable { get; set; } = "";
        public OperatorType Operator;
        public int Value;
        private ObjectField characterField;
        private DropdownField variableDropdown;
        private DropdownField operatorDropdown;
        private IntegerField valueField;
        private Label _warningIcon;

        public void SyncFromUI() => CharacterAsset = characterField?.value as CharacterData ?? CharacterAsset;

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Character Modify Int";
            var inputPort = InstantiatePort(Orientation.Horizontal, Direction.Input, Port.Capacity.Single, typeof(float));
            inputPort.portName = "Input";
            inputContainer.Add(inputPort);
            var outputPort = InstantiatePort(Orientation.Horizontal, Direction.Output, Port.Capacity.Single, typeof(float));
            outputPort.portName = "Output";
            outputContainer.Add(outputPort);

            characterField = new ObjectField("Character") { objectType = typeof(CharacterData) };
            characterField.RegisterValueChangedCallback(evt => { CharacterAsset = evt.newValue as CharacterData; RefreshVariableDropdown(); UpdateValidationState(); GetFirstAncestorOfType<DialogueGraphView>()?.MarkUnsavedChangeWithoutFile(); });
            mainContainer.Add(characterField);

            variableDropdown = new DropdownField("Variable") { choices = new List<string>() };
            variableDropdown.RegisterValueChangedCallback(evt => { SelectedVariable = evt.newValue; UpdateValidationState(); GetFirstAncestorOfType<DialogueGraphView>()?.MarkUnsavedChangeWithoutFile(); });
            mainContainer.Add(variableDropdown);

            var choices = System.Enum.GetNames(typeof(OperatorType));
            operatorDropdown = new DropdownField(choices.ToList(), choices[0]);
            operatorDropdown.label = "Operator";
            operatorDropdown.RegisterValueChangedCallback(evt => { Operator = (OperatorType)System.Enum.Parse(typeof(OperatorType), evt.newValue); UpdateValueFieldVisibility(); GetFirstAncestorOfType<DialogueGraphView>()?.MarkUnsavedChangeWithoutFile(); });
            mainContainer.Add(operatorDropdown);

            valueField = new IntegerField("Value");
            valueField.RegisterValueChangedCallback(evt => { Value = evt.newValue; GetFirstAncestorOfType<DialogueGraphView>()?.MarkUnsavedChangeWithoutFile(); });
            mainContainer.Add(valueField);

            _warningIcon = new Label("⚠️") { tooltip = "Missing Character or Variable assignment", style = { color = new Color(1f, 0.666f, 0f), fontSize = 14f, position = Position.Absolute, right = 30f, top = 2f } };
            titleContainer.Add(_warningIcon);
            UpdateValueFieldVisibility();
            RefreshExpandedState();
            RefreshPorts();
            UpdateValidationState();
        }

        private void UpdateValueFieldVisibility() => valueField.style.display = (Operator == OperatorType.Increment || Operator == OperatorType.Decrement) ? DisplayStyle.None : DisplayStyle.Flex;

        public void UpdateUIFromData()
        {
            characterField?.SetValueWithoutNotify(CharacterAsset);
            RefreshVariableDropdown();
            variableDropdown?.SetValueWithoutNotify(SelectedVariable);
            operatorDropdown?.SetValueWithoutNotify(Operator.ToString());
            valueField.value = Value;
            UpdateValidationState();
        }

        private void RefreshVariableDropdown()
        {
            var choices = new List<string>();
            if (CharacterAsset != null) choices = CharacterAsset.Variables.Select(v => v.VariableName).ToList();
            variableDropdown.choices = choices;

            if (choices.Contains(SelectedVariable))
                variableDropdown.SetValueWithoutNotify(SelectedVariable);
            else if (choices.Count > 0)
            {
                SelectedVariable = choices[0];
                variableDropdown.SetValueWithoutNotify(SelectedVariable);
            }
            else
            {
                SelectedVariable = string.Empty;
                variableDropdown.SetValueWithoutNotify(string.Empty);
            }
        }

        [System.Serializable]
        private class CharacterModifyIntNodeSerializedData { public string CharacterAssetGuid; public string SelectedVariable; public string Operator; public int Value; }

        public override string SerializeNodeData()
        {
            string characterGuid = string.Empty;
            if (CharacterAsset != null) characterGuid = AssetDatabaseHelper.GetAssetGuid(CharacterAsset);
            var data = new CharacterModifyIntNodeSerializedData { CharacterAssetGuid = characterGuid, SelectedVariable = SelectedVariable, Operator = Operator.ToString(), Value = Value };
            return JsonUtility.ToJson(data);
        }

        public override void DeserializeNodeData(string jsonData)
        {
            var data = JsonUtility.FromJson<CharacterModifyIntNodeSerializedData>(jsonData);
            if (!string.IsNullOrEmpty(data.CharacterAssetGuid)) CharacterAsset = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(data.CharacterAssetGuid);
            SelectedVariable = data.SelectedVariable;
            Operator = (OperatorType)Enum.Parse(typeof(OperatorType), data.Operator);
            Value = data.Value;
            UpdateUIFromData();
            UpdateValidationState();
        }

        private void UpdateValidationState()
        {
            if (CharacterAsset == null || string.IsNullOrEmpty(SelectedVariable)) { AddToClassList("node-missing-character-var"); if (_warningIcon != null) _warningIcon.style.display = DisplayStyle.Flex; }
            else { RemoveFromClassList("node-missing-character-var"); if (_warningIcon != null) _warningIcon.style.display = DisplayStyle.None; }
        }
    }
}
#endif