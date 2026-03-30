using DialogueSystem;
using System;

[Serializable]
public class CharacterStringConditionNodeData : BaseNodeData
{
    public string CharacterName;
    public string SelectedVariable;
    public StringComparisonType Comparison;
    public string CompareValue;
}