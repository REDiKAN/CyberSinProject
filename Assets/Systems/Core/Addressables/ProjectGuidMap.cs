using System;
using System.Collections.Generic;
using UnityEngine;

namespace Systems.Core.Addressables
{
    [CreateAssetMenu(fileName = "ProjectGuidMap", menuName = "CyberSin/Addressables/Guid Map")]
    public class ProjectGuidMap : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public string Guid;
            public string Address;
            public string AssetType;
        }

        [SerializeField] private List<Entry> _entries = new();
        private Dictionary<string, string> _guidToAddress;

        public IReadOnlyList<Entry> Entries => _entries;

        public void SetEntries(List<Entry> entries)
        {
            _entries = entries;
            _guidToAddress = null;
        }

        public bool TryGetAddress(string guid, out string address)
        {
            if (_guidToAddress == null)
            {
                _guidToAddress = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var entry in _entries)
                {
                    if (!string.IsNullOrWhiteSpace(entry.Guid) && !string.IsNullOrWhiteSpace(entry.Address))
                    {
                        _guidToAddress[entry.Guid] = entry.Address;
                    }
                }
            }

            return _guidToAddress.TryGetValue(guid, out address);
        }

        public IEnumerable<Entry> GetEntriesForType<T>() where T : UnityEngine.Object
        {
            var requestedType = typeof(T);

            foreach (var entry in _entries)
            {
                if (string.IsNullOrWhiteSpace(entry.AssetType))
                {
                    continue;
                }

                var assetType = Type.GetType(entry.AssetType);
                if (assetType == null)
                {
                    continue;
                }

                if (requestedType.IsAssignableFrom(assetType))
                {
                    yield return entry;
                }
            }
        }
    }
}
