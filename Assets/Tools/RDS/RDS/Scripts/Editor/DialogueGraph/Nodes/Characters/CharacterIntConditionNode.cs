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
    public class CharacterIntConditionNode : BaseConditionNode, ICharacterVariableNode
    {
        public CharacterData CharacterAsset { get; set; }
        public string SelectedVariable { get; set; } = "";
        public ComparisonType Comparison;
        public int CompareValue;

        private ObjectField characterField;
        private DropdownField variableDropdown;
        private DropdownField comparisonDropdown;
        private IntegerField valueField;
        private Label _warningIcon;

        public override void Initialize(Vector2 position)
        {
            base.Initialize(position);
            title = "Character Condition (Int)";

            characterField = new ObjectField("Character") { objectType = typeof(CharacterData) };
            characterField.RegisterValueChangedCallback(evt =>
            {
                CharacterAsset = evt.newValue as CharacterData;
                RefreshVariableDropdown();
                UpdateValidationState();
            });
            mainContainer.Add(characterField);

            variableDropdown = new DropdownField("Variable") { choices = new List<string>() };
            variableDropdown.RegisterValueChangedCallback(evt =>
            {
                SelectedVariable = evt.newValue;
                UpdateValidationState();
            });
            mainContainer.Add(variableDropdown);

            var choices = System.Enum.GetNames(typeof(ComparisonType));
            comparisonDropdown = new DropdownField(choices.ToList(), choices[0]);
            comparisonDropdown.label = "Comparison";
            comparisonDropdown.RegisterValueChangedCallback(evt =>
                Comparison = (ComparisonType)System.Enum.Parse(typeof(ComparisonType), evt.newValue));
            mainContainer.Add(comparisonDropdown);

            valueField = new IntegerField("Value");
            valueField.RegisterValueChangedCallback(evt => CompareValue = evt.newValue);
            mainContainer.Add(valueField);

            _warningIcon = new Label("⚠️")
            {
                tooltip = "Missing Character or Variable assignment",
                style = { color = new Color(1f, 0.666f, 0f), fontSize = 14f, position = Position.Absolute, right = 30f, top = 2f }
            };
            titleContainer.Add(_warningIcon);

            RefreshExpandedState();
            RefreshPorts();
            UpdateValidationState();
        }

        private void RefreshVariableDropdown()
        {
            var choices = new List<string>();
            if (CharacterAsset != null)
            {
                choices = CharacterAsset.Variables.Select(v => v.VariableName).ToList();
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
            comparisonDropdown?.SetValueWithoutNotify(Comparison.ToString());
            valueField.value = CompareValue;
        }

        [System.Serializable]
        private class CharacterIntConditionNodeSerializedData
        {
            public string CharacterAssetGuid;
            public string SelectedVariable;
            public string Comparison;
            public int CompareValue;
        }

        public override string SerializeNodeData()
        {
            string characterGuid = string.Empty;
            if (CharacterAsset != null)
            {
                characterGuid = AssetDatabaseHelper.GetAssetGuid(CharacterAsset);
            }
            var data = new CharacterIntConditionNodeSerializedData
            {
                CharacterAssetGuid = characterGuid,
                SelectedVariable = SelectedVariable,
                Comparison = Comparison.ToString(),
                CompareValue = CompareValue
            };
            return JsonUtility.ToJson(data);
        }

        public override void DeserializeNodeData(string jsonData)
        {
            var data = JsonUtility.FromJson<CharacterIntConditionNodeSerializedData>(jsonData);
            if (!string.IsNullOrEmpty(data.CharacterAssetGuid))
            {
                CharacterAsset = AssetDatabaseHelper.LoadAssetFromGuid<CharacterData>(data.CharacterAssetGuid);
            }
            SelectedVariable = data.SelectedVariable;
            Comparison = (ComparisonType)Enum.Parse(typeof(ComparisonType), data.Comparison);
            CompareValue = data.CompareValue;
            RefreshVariableDropdown();
            UpdateUIFromData();
            UpdateValidationState();
        }

        private void UpdateValidationState()
        {
            if (CharacterAsset == null || string.IsNullOrEmpty(SelectedVariable))
            {
                AddToClassList("node-missing-character-var");
                if (_warningIcon != null) _warningIcon.style.display = DisplayStyle.Flex;
            }
            else
            {
                RemoveFromClassList("node-missing-character-var");
                if (_warningIcon != null) _warningIcon.style.display = DisplayStyle.None;
            }
        }
    }
}
#endif