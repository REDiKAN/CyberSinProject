using System;
using UnityEngine;

namespace DialogueSystem
{
    [Serializable]
    public class CharacterModifyStringNodeData : BaseNodeData
    {
        public string CharacterAssetGuid;
        public string CharacterName;
        public string SelectedVariable;
        public StringOperatorType Operator;
        public string Value;
    }
}