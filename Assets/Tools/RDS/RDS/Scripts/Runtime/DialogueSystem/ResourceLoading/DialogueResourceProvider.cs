using System;
using System.Threading.Tasks;
using UnityEngine;
using Systems.ResourceLoading.Core;

namespace DialogueSystem.ResourceLoading
{
    /// <summary>
    /// Реализация провайдера ресурсов для системы диалогов.
    /// Использует универсальный IResourceLoader для загрузки ассетов.
    /// </summary>
    public class DialogueResourceProvider : IDialogueResourceProvider
    {
        private readonly IResourceLoader _resourceLoader;
        private bool _isInitialized;

        public bool IsInitialized => _isInitialized;

        public DialogueResourceProvider(IResourceLoader resourceLoader)
        {
            _resourceLoader = resourceLoader ?? throw new ArgumentNullException(nameof(resourceLoader));
        }

        public async Task WaitUntilInitializedAsync()
        {
            if (_resourceLoader is ProjectResourceLoader loader)
            {
                await loader.WaitUntilInitializedAsync();
            }
            _isInitialized = true;
        }

        public async Task<Sprite> LoadSpriteByGuidAsync(string guid)
        {
            if (string.IsNullOrEmpty(guid))
                return null;

            // Сначала пробуем загрузить как Sprite
            var sprite = await _resourceLoader.LoadAsync<Sprite>(guid);
            
            // Если не получилось, пробуем загрузить как Texture2D и конвертировать
            if (sprite == null)
            {
                var texture = await _resourceLoader.LoadAsync<UnityEngine.Texture2D>(guid);
                if (texture != null)
                {
                    sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                }
            }

            return sprite;
        }

        public async Task<Sprite> LoadSpriteByPathAsync(string path)
        {
            if (string.IsNullOrEmpty(path))
                return null;

            // Сначала пробуем загрузить как Sprite
            var sprite = await _resourceLoader.LoadAsync<Sprite>(path);
            
            // Если не получилось, пробуем загрузить как Texture2D и конвертировать
            if (sprite == null)
            {
                var texture = await _resourceLoader.LoadAsync<UnityEngine.Texture2D>(path);
                if (texture != null)
                {
                    sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                }
            }

            return sprite;
        }

        public async Task<DialogueContainer> LoadDialogueByGuidAsync(string guid)
        {
            if (string.IsNullOrEmpty(guid))
                return null;

            return await _resourceLoader.LoadAsync<DialogueContainer>(guid);
        }

        public async Task<DialogueContainer> LoadDialogueByPathAsync(string path)
        {
            if (string.IsNullOrEmpty(path))
                return null;

            return await _resourceLoader.LoadAsync<DialogueContainer>(path);
        }

        public async Task<CharacterData> LoadCharacterAsync(string characterName)
        {
            if (string.IsNullOrEmpty(characterName))
                return null;

            string path = $"Characters/{characterName}";
            return await _resourceLoader.LoadAsync<CharacterData>(path);
        }
    }
}
