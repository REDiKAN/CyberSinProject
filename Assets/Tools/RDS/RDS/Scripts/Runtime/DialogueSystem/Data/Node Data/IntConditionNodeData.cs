using DialogueSystem;
using UnityEngine;
using System;

[Serializable]
public class IntConditionNodeData : BaseNodeData
{
    public string SelectedProperty;
    public ComparisonType Comparison;
    public int CompareValue;
}
