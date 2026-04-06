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
    public class CharacterModifyBoolNode : BaseNode
    {
        public CharacterData CharacterAsset;
        public string SelectedVariable = "";
        public BoolOperatorType Operator;
        private ObjectField characterField;
        private DropdownField variableDropdown;
        private DropdownField operatorDropdown;

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Character Modify Bool";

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

            var choices = System.Enum.GetNames(typeof(BoolOperatorType));
            operatorDropdown = new DropdownField(choices.ToList(), choices[0]);
            operatorDropdown.label = "Operator";
            operatorDropdown.RegisterValueChangedCallback(evt =>
                Operator = (BoolOperatorType)System.Enum.Parse(typeof(BoolOperatorType), evt.newValue));
            mainContainer.Add(operatorDropdown);

            RefreshExpandedState();
            RefreshPorts();
        }

        private void RefreshVariableDropdown()
        {
            var choices = new List<string>();
            if (CharacterAsset != null)
            {
                choices = CharacterAsset.Variables.Where(v => v.Type == VariableType.Bool).Select(v => v.VariableName).ToList();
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
        }

        [System.Serializable]
        private class SerializedData
        {
            public string CharacterAssetGuid;
            public string SelectedVariable;
            public string Operator;
        }

        public override string SerializeNodeData()
        {
            var data = new SerializedData
            {
                CharacterAssetGuid = CharacterAsset ? AssetDatabaseHelper.GetAssetGuid(CharacterAsset) : "",
                SelectedVariable = SelectedVariable,
                Operator = Operator.ToString()
            };
            return JsonUtility.ToJson(data);
        }

        public override void DeserializeNodeData(string jsonData)
        {
            var data = JsonUtility.FromJson<SerializedData>(jsonData);
            if (!string.IsNullOrEmpty(data.CharacterAssetGuid))
                CharacterAsset = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(data.CharacterAssetGuid);
            SelectedVariable = data.SelectedVariable;
            Operator = (BoolOperatorType)Enum.Parse(typeof(BoolOperatorType), data.Operator);
            UpdateUIFromData();
        }
    }
}
#endif