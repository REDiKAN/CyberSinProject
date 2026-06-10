using DialogueSystem;
using System;

[Serializable]
public class CharacterModifyFloatNodeData : BaseNodeData
{
    public string CharacterAssetGuid;
    public string CharacterName;
    public string SelectedVariable;
    public FloatOperatorType Operator;
    public float Value;
}