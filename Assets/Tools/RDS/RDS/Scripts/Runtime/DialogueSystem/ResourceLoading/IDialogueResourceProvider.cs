using System;
using System.Threading.Tasks;
using UnityEngine;

namespace DialogueSystem.ResourceLoading
{
    /// <summary>
    /// Интерфейс провайдера ресурсов для системы диалогов.
    /// Отвечает за загрузку спрайтов, фонов, диалогов и персонажей.
    /// </summary>
    public interface IDialogueResourceProvider
    {
        Task<Sprite> LoadSpriteByGuidAsync(string guid);
        Task<Sprite> LoadSpriteByPathAsync(string path);
        Task<DialogueContainer> LoadDialogueByGuidAsync(string guid);
        Task<DialogueContainer> LoadDialogueByPathAsync(string path);
        Task<CharacterData> LoadCharacterAsync(string characterName);
        bool IsInitialized { get; }
        Task WaitUntilInitializedAsync();
    }
}
