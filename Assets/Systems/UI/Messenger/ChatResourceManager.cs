using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CustomLogger;
using Systems.ResourceLoading.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Systems.UI.Messenger
{
    /// <summary>
    /// Единая точка загрузки ресурсов для чат-системы.
    /// Делегирует всё через IResourceLoader. Убирает прямые обращения к ProjectAssetCache из кастомных элементов.
    /// </summary>
    public class ChatResourceManager
    {
        private readonly IResourceLoader _resourceLoader;
        private readonly Dictionary<string, VisualTreeAsset> _templateCache = new Dictionary<string, VisualTreeAsset>();
        private readonly Dictionary<string, Sprite> _avatarCache = new Dictionary<string, Sprite>();

        public bool IsInitialized => _resourceLoader != null && _resourceLoader.IsInitialized;

        public ChatResourceManager(IResourceLoader resourceLoader)
        {
            _resourceLoader = resourceLoader ?? throw new ArgumentNullException(nameof(resourceLoader));
        }

        /// <summary>
        /// Загружает UXML-шаблон по пути. Кэширует результат.
        /// </summary>
        public VisualTreeAsset LoadTemplate(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                CUL.LogWarning("[ChatResourceManager] LoadTemplate: path is null or empty");
                return null;
            }

            if (_templateCache.TryGetValue(path, out var cached))
                return cached;

            if (_resourceLoader == null || !_resourceLoader.IsInitialized)
            {
                CUL.LogWarning($"[ChatResourceManager] ResourceLoader not ready for template: {path}");
                return null;
            }

            try
            {
                var task = _resourceLoader.LoadAsync<VisualTreeAsset>(path);
                task.Wait();
                var template = task.Result;

                if (template != null)
                    _templateCache[path] = template;
                else
                    CUL.LogWarning($"[ChatResourceManager] Template not found: {path}");

                return template;
            }
            catch (Exception ex)
            {
                CUL.LogError($"[ChatResourceManager] Failed to load template '{path}': {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Асинхронная загрузка шаблона. Используется при инициализации.
        /// </summary>
        public async Task<VisualTreeAsset> LoadTemplateAsync(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (_templateCache.TryGetValue(path, out var cached)) return cached;
            if (_resourceLoader == null || !_resourceLoader.IsInitialized)
            {
                CUL.LogWarning($"[ChatResourceManager] ResourceLoader not ready for async template: {path}");
                return null;
            }

            try
            {
                var template = await _resourceLoader.LoadAsync<VisualTreeAsset>(path);
                if (template != null)
                    _templateCache[path] = template;
                return template;
            }
            catch (Exception ex)
            {
                CUL.LogError($"[ChatResourceManager] Async load failed for '{path}': {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Загружает аватар персонажа. Кэширует результат.
        /// </summary>
        public Sprite LoadAvatar(string characterName, string avatarId)
        {
            var path = $"Characters/{characterName}/Avatars/{avatarId}";

            if (_avatarCache.TryGetValue(path, out var cached))
                return cached;

            if (_resourceLoader == null || !_resourceLoader.IsInitialized)
            {
                CUL.LogWarning($"[ChatResourceManager] ResourceLoader not ready for avatar: {path}");
                return null;
            }

            try
            {
                var task = _resourceLoader.LoadAsync<Sprite>(path);
                task.Wait();
                var sprite = task.Result;

                if (sprite != null)
                    _avatarCache[path] = sprite;

                return sprite;
            }
            catch (Exception ex)
            {
                CUL.LogError($"[ChatResourceManager] Failed to load avatar '{path}': {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Загружает спрайт по произвольному пути.
        /// </summary>
        public Sprite LoadSprite(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;

            if (_resourceLoader == null || !_resourceLoader.IsInitialized)
            {
                CUL.LogWarning($"[ChatResourceManager] ResourceLoader not ready for sprite: {path}");
                return null;
            }

            try
            {
                var task = _resourceLoader.LoadAsync<Sprite>(path);
                task.Wait();
                return task.Result;
            }
            catch (Exception ex)
            {
                CUL.LogError($"[ChatResourceManager] Failed to load sprite '{path}': {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Очищает кэши. Вызывать при смене сцены или сбросе системы.
        /// </summary>
        public void ClearCache()
        {
            _templateCache.Clear();
            _avatarCache.Clear();
            CUL.Log("[ChatResourceManager] Caches cleared");
        }
    }
}
