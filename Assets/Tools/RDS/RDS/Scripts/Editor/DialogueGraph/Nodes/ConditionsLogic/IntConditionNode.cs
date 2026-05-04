using System.Collections.Generic;
using UnityEngine.UIElements;
using System.Linq;
using UnityEngine;
using DialogueSystem;
using System;

public class IntConditionNode : BaseConditionNode, IPropertyNode
{
    public string SelectedProperty;
    public ComparisonType Comparison;
    public int CompareValue;

    private DropdownField propertyDropdown;
    private DropdownField comparisonDropdown;
    private IntegerField valueField;

    public override void Initialize(Vector2 position)
    {
        base.Initialize(position);
        title = "Condition (Int)";

        // Property dropdown
        propertyDropdown = new DropdownField("Property");
        propertyDropdown.choices = new List<string>();
        propertyDropdown.RegisterValueChangedCallback(evt =>
        {
            SelectedProperty = evt.newValue;
        });
        mainContainer.Add(propertyDropdown);

        // Comparison dropdown
        comparisonDropdown = new DropdownField("Comparison");
        comparisonDropdown.choices = System.Enum.GetNames(typeof(ComparisonType)).ToList();
        comparisonDropdown.RegisterValueChangedCallback(evt =>
        {
            Comparison = (ComparisonType)System.Enum.Parse(typeof(ComparisonType), evt.newValue);
        });
        mainContainer.Add(comparisonDropdown);

        // Value field
        valueField = new IntegerField("Value");
        valueField.RegisterValueChangedCallback(evt => CompareValue = evt.newValue);
        mainContainer.Add(valueField);

        // �������� ������� ��� ���������� � ������
        this.RegisterCallback<AttachToPanelEvent>(OnAttachToPanel);
    }

    private void OnAttachToPanel(AttachToPanelEvent evt)
    {
        // ������ ���� �������� � ���� � ����� �������� ������ � DialogueGraphView
        RefreshPropertyDropdown();
        this.UnregisterCallback<AttachToPanelEvent>(OnAttachToPanel);
    }
    public void SetInitialData(string property, ComparisonType comparison, int value)
    {
        SelectedProperty = property;
        Comparison = comparison;
        CompareValue = value;
    }
    public void RefreshPropertyDropdown()
    {
        // �������� �������� �� �����
        var graphView = GetFirstAncestorOfType<DialogueGraphView>();
        if (graphView != null && propertyDropdown != null)
        {
            propertyDropdown.choices = graphView.IntExposedProperties
                .Where(p => p != null)
                .Select(p => p.PropertyName)
                .ToList();

            // ���� ���� ��������, �������� ������ �� ���������
            if (propertyDropdown.choices.Count > 0 && string.IsNullOrEmpty(SelectedProperty))
            {
                propertyDropdown.value = propertyDropdown.choices[0];
                SelectedProperty = propertyDropdown.choices[0];
            }
            else if (!string.IsNullOrEmpty(SelectedProperty))
            {
                propertyDropdown.value = SelectedProperty;
            }
        }
    }

    /// <summary>
    /// ��������� UI-�������� �� ������ ������� �������� �����.
    /// �������� ����� �������� ������ � ���������� ���� � ����.
    /// </summary>
    public void UpdateUIFromData()
    {
        if (propertyDropdown != null && comparisonDropdown != null && valueField != null)
        {
            propertyDropdown.value = SelectedProperty;
            comparisonDropdown.value = Comparison.ToString();
            valueField.value = CompareValue;
        }
    }
    [System.Serializable]
    private class IntConditionNodeSerializedData
    {
        public string SelectedProperty;
        public string Comparison;
        public int CompareValue;
    }

    public override string SerializeNodeData()
    {
        var data = new IntConditionNodeSerializedData
        {
            SelectedProperty = SelectedProperty,
            Comparison = Comparison.ToString(),
            CompareValue = CompareValue
        };
        return JsonUtility.ToJson(data);
    }

    public override void DeserializeNodeData(string jsonData)
    {
        var data = JsonUtility.FromJson<IntConditionNodeSerializedData>(jsonData);
        SelectedProperty = data.SelectedProperty;
        Comparison = (ComparisonType)Enum.Parse(typeof(ComparisonType), data.Comparison);
        CompareValue = data.CompareValue;

        // �������������� UI
        RefreshPropertyDropdown();
        UpdateUIFromData();
    }
}