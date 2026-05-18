using System;
using System.Threading.Tasks;
using Systems.Core.Addressables;
using UnityEngine;

namespace Systems.ResourceLoading.Core
{
    public class ProjectResourceLoader : IResourceLoader
    {
        private readonly ProjectAssetCache _assetCache;

        public bool IsInitialized => _assetCache != null && _assetCache.IsInitialized;

        public ProjectResourceLoader(ProjectAssetCache assetCache)
        {
            _assetCache = assetCache ?? throw new ArgumentNullException(nameof(assetCache));
        }

        public async Task<T> LoadAsync<T>(string address) where T : UnityEngine.Object
        {
            if (!IsInitialized) await _assetCache.InitializeAsync();
            return await _assetCache.GetAssetAsync<T>(address);
        }

        public async Task<T> LoadByGuidAsync<T>(string guid) where T : UnityEngine.Object
        {
            if (!IsInitialized) await _assetCache.InitializeAsync();
            // В кэше метод синхронный, но мы возвращаем Task для соответствия интерфейсу
            return _assetCache.GetAssetByGuid<T>(guid);
        }

        public async Task WaitUntilInitialized()
        {
            if (_assetCache != null) await _assetCache.InitializeAsync();
        }

        public void Unload<T>(T asset) where T : UnityEngine.Object { }
        public void UnloadAll<T>() where T : UnityEngine.Object { }
    }
}