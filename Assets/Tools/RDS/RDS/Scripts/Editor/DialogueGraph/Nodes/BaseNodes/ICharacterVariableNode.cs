#if UNITY_EDITOR
using UnityEngine;

namespace DialogueSystem.Editor
{
    public interface ICharacterVariableNode
    {
        CharacterData CharacterAsset { get; }
        string SelectedVariable { get; }
    }
}
#endif