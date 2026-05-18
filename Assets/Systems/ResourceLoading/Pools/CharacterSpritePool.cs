using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CustomLogger;
using Systems.Core.Addressables;
using Systems.ResourceLoading.Core;
using UnityEngine;

namespace Systems.ResourceLoading.Pools
{
    /// <summary>
    /// LRU-кэш спрайтов персонажей с жёстким лимитом памяти.
    /// Активные (pinned) спрайты не вытесняются.
    /// </summary>
    public class CharacterSpritePool
    {
        private readonly IResourceLoader _loader;
        private readonly long _maxBytes;
        private long _currentBytes;

        // address -> entry
        private readonly Dictionary<string, PoolEntry> _cache = new(StringComparer.Ordinal);
        // LRU: голова — самый старый, хвост — самый свежий
        private readonly LinkedList<string> _lru = new();
        // pinned addresses
        private readonly HashSet<string> _pinned = new(StringComparer.Ordinal);

        private class PoolEntry
        {
            public Sprite Sprite;
            public long SizeBytes;
            public LinkedListNode<string> LruNode;
        }

        public CharacterSpritePool(IResourceLoader loader, long maxBytes)
        {
            _loader = loader ?? throw new ArgumentNullException(nameof(loader));
            _maxBytes = maxBytes;
            _currentBytes = 0;
        }

        /// <summary>
        /// Получает спрайт из пула. Hit — мгновенно, miss — асинхронная загрузка.
        /// </summary>
        public async Task<Sprite> GetAsync(string address)
        {
            if (string.IsNullOrEmpty(address)) return null;

            if (_cache.TryGetValue(address, out var entry))
            {
                // Обновляем LRU
                _lru.Remove(entry.LruNode);
                entry.LruNode = _lru.AddLast(address);
                return entry.Sprite;
            }

            // Miss: загружаем
            var sprite = await _loader.LoadAsync<Sprite>(address);
            if (sprite == null)
            {
                var texture = await _loader.LoadAsync<Texture2D>(address);
                if (texture != null)
                {
                    sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                }
            }
            if (sprite == null)
            {
                CUL.LogWarning($"CharacterSpritePool] Спрайт - is null");
                return null;
            }

            long size = EstimateSize(sprite);

            // Вытесняем, если не хватает места
            while (_currentBytes + size > _maxBytes && _lru.Count > 0)
            {
                if (!EvictOne()) break; // все оставшиеся — pinned
            }

            // Если всё ещё не влезаем и нет чего вытеснять — грузим вне пула
            if (_currentBytes + size > _maxBytes)
            {
                CUL.LogWarning($"[CharacterSpritePool] Спрайт {address} ({size / 1024 / 1024}MB) не влезает в лимит. Direct load.");
                return sprite; // возвращаем, но не кэшируем
            }

            var node = _lru.AddLast(address);
            _cache[address] = new PoolEntry
            {
                Sprite = sprite,
                SizeBytes = size,
                LruNode = node
            };
            _currentBytes += size;

            return sprite;
        }

        /// <summary>
        /// Помечает спрайт как активно используемый (не вытеснять).
        /// </summary>
        public void Pin(string address)
        {
            if (string.IsNullOrEmpty(address)) return;
            _pinned.Add(address);
        }

        /// <summary>
        /// Снимает пометку активного использования.
        /// </summary>
        public void Unpin(string address)
        {
            if (string.IsNullOrEmpty(address)) return;
            _pinned.Remove(address);
        }

        /// <summary>
        /// Fire-and-forget предзагрузка списка адресов.
        /// </summary>
        public async void PredictiveLoadAsync(IEnumerable<string> addresses)
        {
            if (addresses == null) return;
            var tasks = addresses
                .Where(a => !string.IsNullOrEmpty(a) && !_cache.ContainsKey(a))
                .Select(a => GetAsync(a))
                .ToList();

            if (tasks.Count == 0) return;

            try
            {
                await Task.WhenAll(tasks);
                CUL.Log($"[CharacterSpritePool] Predictive load завершён: {tasks.Count} спрайтов");
            }
            catch (Exception ex)
            {
                CUL.LogWarning($"[CharacterSpritePool] Predictive load ошибка: {ex.Message}");
            }
        }

        /// <summary>
        /// Очищает весь пул (выгружает все кэшированные спрайты).
        /// </summary>
        public void Clear()
        {
            foreach (var kvp in _cache)
            {
                ProjectAssetCache.Instance?.ReleaseAsset(kvp.Key);
            }
            _cache.Clear();
            _lru.Clear();
            _pinned.Clear();
            _currentBytes = 0;
            CUL.Log("[CharacterSpritePool] Пул очищен");
        }

        private bool EvictOne()
        {
            var oldest = _lru.First;
            if (oldest == null) return false;

            string address = oldest.Value;
            if (_pinned.Contains(address)) return false;

            _lru.RemoveFirst();
            if (_cache.TryGetValue(address, out var entry))
            {
                _currentBytes -= entry.SizeBytes;
                _cache.Remove(address);
                ProjectAssetCache.Instance?.ReleaseAsset(address);
            }
            return true;
        }

        private static long EstimateSize(Sprite sprite)
        {
            if (sprite?.texture == null) return 1024 * 1024; // 1 MB fallback
            var t = sprite.texture;
            // RGBA32 uncompressed upper bound
            return (long)t.width * t.height * 4;
        }
    }
}