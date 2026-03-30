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
    public class CharacterModifyStringNode : BaseNode
    {
        public CharacterData CharacterAsset;
        public string SelectedVariable = "";
        public StringOperatorType Operator;
        public string Value;
        private ObjectField characterField;
        private DropdownField variableDropdown;
        private DropdownField operatorDropdown;
        private TextField valueField;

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
            characterField.RegisterValueChangedCallback(evt =>
            {
                CharacterAsset = evt.newValue as CharacterData;
                RefreshVariableDropdown();
            });
            mainContainer.Add(characterField);

            variableDropdown = new DropdownField("Variable") { choices = new List<string>() };
            variableDropdown.RegisterValueChangedCallback(evt => SelectedVariable = evt.newValue);
            mainContainer.Add(variableDropdown);

            var choices = System.Enum.GetNames(typeof(StringOperatorType));
            operatorDropdown = new DropdownField(choices.ToList(), choices[0]);
            operatorDropdown.label = "Operator";
            operatorDropdown.RegisterValueChangedCallback(evt =>
            {
                Operator = (StringOperatorType)System.Enum.Parse(typeof(StringOperatorType), evt.newValue);
                UpdateValueFieldVisibility();
            });
            mainContainer.Add(operatorDropdown);

            valueField = new TextField("Value");
            valueField.RegisterValueChangedCallback(evt => Value = evt.newValue);
            mainContainer.Add(valueField);

            UpdateValueFieldVisibility();
            RefreshExpandedState();
            RefreshPorts();
        }

        private void UpdateValueFieldVisibility()
        {
            valueField.style.display = (Operator == StringOperatorType.Clear) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void RefreshVariableDropdown()
        {
            var choices = new List<string>();
            if (CharacterAsset != null)
            {
                choices = CharacterAsset.Variables.Where(v => v.Type == VariableType.String).Select(v => v.VariableName).ToList();
            }
            variableDropdown.choices = choices;
            if (!string.IsNullOrEmpty(SelectedVariable) && choices.Contains(SelectedVariable))
                variableDropdown.value = SelectedVariable;
            else if (choices.Count > 0)
                variableDropdown.value = choices[0];
        }

        public void UpdateUIFromData()
        {
            characterField?.SetValueWithoutNotify(CharacterAsset);
            RefreshVariableDropdown();
            variableDropdown?.SetValueWithoutNotify(SelectedVariable);
            operatorDropdown?.SetValueWithoutNotify(Operator.ToString());
            valueField?.SetValueWithoutNotify(Value);
        }

        [System.Serializable]
        private class CharacterModifyStringNodeSerializedData
        {
            public string CharacterAssetGuid;
            public string SelectedVariable;
            public string Operator;
            public string Value;
        }

        public override string SerializeNodeData()
        {
            var data = new CharacterModifyStringNodeSerializedData
            {
                CharacterAssetGuid = CharacterAsset ? AssetDatabaseHelper.GetAssetGuid(CharacterAsset) : "",
                SelectedVariable = SelectedVariable,
                Operator = Operator.ToString(),
                Value = Value
            };
            return JsonUtility.ToJson(data);
        }

        public override void DeserializeNodeData(string jsonData)
        {
            var data = JsonUtility.FromJson<CharacterModifyStringNodeSerializedData>(jsonData);
            if (!string.IsNullOrEmpty(data.CharacterAssetGuid))
                CharacterAsset = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(data.CharacterAssetGuid);
            SelectedVariable = data.SelectedVariable;
            Operator = (StringOperatorType)Enum.Parse(typeof(StringOperatorType), data.Operator);
            Value = data.Value;
            UpdateUIFromData();
        }
    }
}
#endif