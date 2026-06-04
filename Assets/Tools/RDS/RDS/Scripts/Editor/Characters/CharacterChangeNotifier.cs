#if UNITY_EDITOR
using System;

namespace DialogueSystem.Editor
{
    public static class CharacterChangeNotifier
    {
        public static event Action<CharacterData> OnCharacterChanged;
        public static event Action<string> OnCharacterDeleted;

        public static void NotifySaved(CharacterData character)
            => OnCharacterChanged?.Invoke(character);

        public static void NotifyDeleted(string characterName)
            => OnCharacterDeleted?.Invoke(characterName);
    }
}
#endif