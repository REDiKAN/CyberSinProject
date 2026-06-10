using DialogueSystem;
using System;

[Serializable]
public class CharacterIntConditionNodeData : BaseNodeData
{
    public string CharacterAssetGuid;
    public string CharacterName;
    public string SelectedVariable;
    public ComparisonType Comparison;
    public int CompareValue;
}