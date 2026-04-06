using DialogueSystem;
using System;

[Serializable]
public class CharacterBoolConditionNodeData : BaseNodeData
{
    public string CharacterName;
    public string SelectedVariable;
    public BoolComparisonType Comparison;
    public bool CompareValue;
}