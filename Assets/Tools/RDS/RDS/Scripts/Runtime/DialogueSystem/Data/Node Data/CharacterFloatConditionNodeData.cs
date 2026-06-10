using DialogueSystem;
using System;

[Serializable]
public class CharacterFloatConditionNodeData : BaseNodeData
{
    public string CharacterAssetGuid;
    public string CharacterName;
    public string SelectedVariable;
    public ComparisonType Comparison;
    public float CompareValue;
}