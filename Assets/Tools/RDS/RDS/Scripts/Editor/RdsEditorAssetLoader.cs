#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public static class RdsEditorAssetLoader
{
    public static StyleSheet LoadStyleSheet(string address)
    {
        return ProjectAddressablesSetup.LoadByLegacyAddress<StyleSheet>(address);
    }

    public static Sprite LoadSprite(string address)
    {
        return ProjectAddressablesSetup.LoadByLegacyAddress<Sprite>(address);
    }

    public static CharacterData LoadCharacter(string address)
    {
        return ProjectAddressablesSetup.LoadByLegacyAddress<CharacterData>(address);
    }

    public static DialogueContainer LoadDialogue(string address)
    {
        return ProjectAddressablesSetup.LoadByLegacyAddress<DialogueContainer>(address);
    }
}
#endif
