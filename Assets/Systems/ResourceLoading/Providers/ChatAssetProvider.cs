using System;
using System.Threading.Tasks;
using Systems.ResourceLoading.Core;
using Systems.ResourceLoading.Models;
using UnityEngine;

namespace Systems.ResourceLoading.Providers
{
    /// <summary>
    /// Интерфейс провайдера ассетов для чат-режима.
    /// </summary>
    public interface IChatAssetProvider
    {
        Task<Sprite> GetAvatarAsync(string characterName, string avatarId);
        Task<ChatMessageData> CreateMessageDataAsync(
            string text,
            string senderName,
            string avatarId = null,
            string characterName = null,
            bool isUser = false,
            int delayMs = 1000);
    }

    /// <summary>
    /// Провайдер ассетов для чат-режима.
    /// </summary>
    public class ChatAssetProvider : IChatAssetProvider
    {
        private readonly IResourceLoader _resourceLoader;

        public ChatAssetProvider(IResourceLoader resourceLoader)
        {
            _resourceLoader = resourceLoader ?? throw new ArgumentNullException(nameof(resourceLoader));
        }

        public async Task<Sprite> GetAvatarAsync(string characterName, string avatarId)
        {
            if (string.IsNullOrEmpty(characterName))
            {
                Debug.LogWarning("[ChatAssetProvider] Пустое имя персонажа");
                return null;
            }

            string path = $"Characters/{characterName}/Avatars/{avatarId}";
            Debug.Log($"[ChatAssetProvider] Загрузка аватара: {path}");

            Sprite avatar = await _resourceLoader.LoadAsync<Sprite>(path);

            if (avatar == null)
            {
                Debug.LogWarning($"[ChatAssetProvider] Аватар '{path}' не найден");
            }

            return avatar;
        }

        public async Task<ChatMessageData> CreateMessageDataAsync(
            string text,
            string senderName,
            string avatarId = null,
            string characterName = null,
            bool isUser = false,
            int delayMs = 1000)
        {
            Sprite avatar = null;

            // Если указан characterName и avatarId, загружаем аватар
            if (!string.IsNullOrEmpty(characterName) && !string.IsNullOrEmpty(avatarId))
            {
                avatar = await GetAvatarAsync(characterName, avatarId);
            }

            return new ChatMessageData(text, senderName, avatar, null, isUser, delayMs);
        }
    }
}
