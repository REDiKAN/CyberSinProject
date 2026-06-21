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
    public class CharacterModifyStringNode : BaseNode, ICharacterVariableNode
    {
        public CharacterData CharacterAsset { get; set; }
        public string SelectedVariable { get; set; } = "";
        public StringOperatorType Operator;
        public string Value;
        private ObjectField characterField;
        private DropdownField variableDropdown;
        private DropdownField operatorDropdown;
        private TextField valueField;
        private Label _warningIcon;

        public void SyncFromUI() => CharacterAsset = characterField?.value as CharacterData ?? CharacterAsset;

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Character Modify String";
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

            var choices = System.Enum.GetNames(typeof(StringOperatorType));
            operatorDropdown = new DropdownField(choices.ToList(), choices[0]);
            operatorDropdown.label = "Operator";
            operatorDropdown.RegisterValueChangedCallback(evt => { Operator = (StringOperatorType)System.Enum.Parse(typeof(StringOperatorType), evt.newValue); UpdateValueFieldVisibility(); GetFirstAncestorOfType<DialogueGraphView>()?.MarkUnsavedChangeWithoutFile(); });
            mainContainer.Add(operatorDropdown);

            valueField = new TextField("Value");
            valueField.RegisterValueChangedCallback(evt => { Value = evt.newValue; GetFirstAncestorOfType<DialogueGraphView>()?.MarkUnsavedChangeWithoutFile(); });
            mainContainer.Add(valueField);

            _warningIcon = new Label("⚠️") { tooltip = "Missing Character or Variable assignment", style = { color = new Color(1f, 0.666f, 0f), fontSize = 14f, position = Position.Absolute, right = 30f, top = 2f } };
            titleContainer.Add(_warningIcon);
            UpdateValueFieldVisibility();
            RefreshExpandedState();
            RefreshPorts();
            UpdateValidationState();
        }

        private void UpdateValueFieldVisibility() => valueField.style.display = (Operator == StringOperatorType.Clear) ? DisplayStyle.None : DisplayStyle.Flex;

        private void RefreshVariableDropdown()
        {
            var choices = new List<string>();
            if (CharacterAsset != null) choices = CharacterAsset.Variables.Where(v => v.Type == VariableType.String).Select(v => v.VariableName).ToList();
            variableDropdown.choices = choices;

            if (choices.Contains(SelectedVariable)) variableDropdown.SetValueWithoutNotify(SelectedVariable);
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

        public void UpdateUIFromData()
        {
            characterField?.SetValueWithoutNotify(CharacterAsset);
            RefreshVariableDropdown();
            variableDropdown?.SetValueWithoutNotify(SelectedVariable);
            operatorDropdown?.SetValueWithoutNotify(Operator.ToString());
            valueField?.SetValueWithoutNotify(Value);
            UpdateValidationState();
        }

        [System.Serializable]
        private class CharacterModifyStringNodeSerializedData { public string CharacterAssetGuid; public string SelectedVariable; public string Operator; public string Value; }

        public override string SerializeNodeData()
        {
            var data = new CharacterModifyStringNodeSerializedData { CharacterAssetGuid = CharacterAsset ? AssetDatabaseHelper.GetAssetGuid(CharacterAsset) : "", SelectedVariable = SelectedVariable, Operator = Operator.ToString(), Value = Value };
            return JsonUtility.ToJson(data);
        }

        public override void DeserializeNodeData(string jsonData)
        {
            var data = JsonUtility.FromJson<CharacterModifyStringNodeSerializedData>(jsonData);
            if (!string.IsNullOrEmpty(data.CharacterAssetGuid)) CharacterAsset = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(data.CharacterAssetGuid);
            SelectedVariable = data.SelectedVariable;
            Operator = (StringOperatorType)Enum.Parse(typeof(StringOperatorType), data.Operator);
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