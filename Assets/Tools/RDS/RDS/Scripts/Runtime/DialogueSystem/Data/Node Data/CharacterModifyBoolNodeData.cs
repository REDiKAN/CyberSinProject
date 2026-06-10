using DialogueSystem;
using System;

[Serializable]
public class CharacterModifyBoolNodeData : BaseNodeData
{
    public string CharacterAssetGuid;
    public string CharacterName;
    public string SelectedVariable;
    public BoolOperatorType Operator;
}