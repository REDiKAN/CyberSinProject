using System;
using System.Threading.Tasks;
using Systems.ResourceLoading.Core;
using Systems.ResourceLoading.Models;
using UnityEngine;

namespace Systems.ResourceLoading.Providers
{
    /// <summary>
    /// Интерфейс провайдера ассетов для новелл-режима.
    /// Отвечает за загрузку и подготовку данных для отображения.
    /// </summary>
    public interface INovelAssetProvider
    {
        Task<BackgroundVisualData> GetBackgroundAsync(string backgroundId);
        Task<CharacterVisualData> GetCharacterAsync(string characterName, int slotIndex, string pose = "normal");
    }

    /// <summary>
    /// Провайдер ассетов для новелл-режима.
    /// Использует IResourceLoader для загрузки ресурсов.
    /// </summary>
    public class NovelAssetProvider : INovelAssetProvider
    {
        private readonly IResourceLoader _resourceLoader;

        public NovelAssetProvider(IResourceLoader resourceLoader)
        {
            _resourceLoader = resourceLoader ?? throw new ArgumentNullException(nameof(resourceLoader));
        }

        public async Task<BackgroundVisualData> GetBackgroundAsync(string backgroundId)
        {
            if (string.IsNullOrEmpty(backgroundId))
            {
                Debug.LogWarning("[NovelAssetProvider] Пустой backgroundId");
                return null;
            }

            // Формируем путь к фону
            string path = $"Characters/Backgrounds/{backgroundId}";
            
            Debug.Log($"[NovelAssetProvider] Загрузка фона: {path}");
            
            Sprite sprite = await _resourceLoader.LoadAsync<Sprite>(path);
            
            if (sprite == null)
            {
                Debug.LogWarning($"[NovelAssetProvider] Фон '{path}' не найден");
                return null;
            }

            return new BackgroundVisualData(sprite, backgroundId);
        }

        public async Task<CharacterVisualData> GetCharacterAsync(string characterName, int slotIndex, string pose = "normal")
        {
            if (string.IsNullOrEmpty(characterName))
            {
                Debug.LogWarning("[NovelAssetProvider] Пустое имя персонажа");
                return null;
            }

            // Формируем путь к спрайту персонажа
            string path = $"Characters/{characterName}/{pose}";
            
            Debug.Log($"[NovelAssetProvider] Загрузка персонажа: {path}");
            
            Sprite sprite = await _resourceLoader.LoadAsync<Sprite>(path);
            
            if (sprite == null)
            {
                Debug.LogWarning($"[NovelAssetProvider] Персонаж '{path}' не найден");
                return null;
            }

            return new CharacterVisualData(characterName, sprite, slotIndex, pose);
        }
    }
}
