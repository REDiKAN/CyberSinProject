using System;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Systems.ResourceLoading.Core
{
    /// <summary>
    /// Реализация IResourceLoader на основе ProjectAssetCache и Addressables.
    /// Использует современный асинхронный API для корректной инициализации.
    /// </summary>
    public class ProjectResourceLoader : IResourceLoader
    {
        private readonly ProjectAssetCache _assetCache;
        private Task _initializationTask;

        public bool IsInitialized => _assetCache != null && _assetCache.IsInitialized;

        public ProjectResourceLoader(ProjectAssetCache assetCache)
        {
            _assetCache = assetCache ?? throw new ArgumentNullException(nameof(assetCache));
        }

        public async Task<T> LoadAsync<T>(string address) where T : UnityEngine.Object
        {
            if (!IsInitialized)
            {
                await WaitUntilInitialized();
            }

            if (!IsInitialized)
            {
                Debug.LogError($"[ProjectResourceLoader] Failed to load '{address}': loader not initialized.");
                return null;
            }

            // Используем существующий синхронный метод, но оборачиваем в Task
            // В будущем можно переделать на полностью асинхронную загрузку
            return await Task.FromResult(_assetCache.GetAsset<T>(address));
        }

        public async Task<T> LoadByGuidAsync<T>(string guid) where T : UnityEngine.Object
        {
            if (!IsInitialized)
            {
                await WaitUntilInitialized();
            }

            if (!IsInitialized)
            {
                Debug.LogError($"[ProjectResourceLoader] Failed to load by guid '{guid}': loader not initialized.");
                return null;
            }

            return await Task.FromResult(_assetCache.GetAssetByGuid<T>(guid));
        }

        public async Task WaitUntilInitialized()
        {
            if (IsInitialized)
            {
                return;
            }

            // Ждём инициализации через IEnumerator
            var enumerator = _assetCache.WaitUntilInitialized();
            while (enumerator.MoveNext())
            {
                await Task.Yield();
            }
        }

        public void Unload<T>(T asset) where T : UnityEngine.Object
        {
            if (asset == null) return;

            // Находим handle для этого ассета и выгружаем
            // Это упрощённая реализация - в Production нужно отслеживать handles
            Resources.UnloadUnusedAssets();
        }

        public void UnloadAll<T>() where T : UnityEngine.Object
        {
            // Выгрузка всех ресурсов типа T
            // В Production нужно использовать адресаблы с трекингом handles
            Resources.UnloadUnusedAssets();
        }
    }
}
