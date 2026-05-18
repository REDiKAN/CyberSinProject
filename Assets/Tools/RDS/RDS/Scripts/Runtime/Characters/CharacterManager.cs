using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Systems.Core.Addressables;
using UnityEngine;

public class CharacterManager : MonoBehaviour
{
    private static CharacterManager _instance;
    public static CharacterManager Instance => _instance;

    private Dictionary<string, CharacterData> characterCache = new Dictionary<string, CharacterData>();
    private bool _isLoaded = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        _instance = null;
    }

    private void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public async Task InitializeAsync()
    {
        if (_isLoaded) return;
        
        var cache = ProjectAssetCache.Instance;
        if (cache == null) return;

        if (!cache.IsInitialized) await cache.InitializeAsync();

        // ГАРАНТИРУЕМ, что все персонажи загружены в память
        await cache.LoadAssetsByTypeAsync<CharacterData>();

        var characters = cache.GetAssetsOfType<CharacterData>();
        
        characterCache.Clear();
        foreach (var character in characters)
        {
            if (character != null && !string.IsNullOrEmpty(character.name))
                characterCache[character.name] = character;
        }
        
        _isLoaded = true;
        Debug.Log($"[CharacterManager] Проиндексировано {characterCache.Count} персонажей.");
    }

    public CharacterData GetCharacter(string characterName)
    {
        if (string.IsNullOrEmpty(characterName)) return null;

        // 1. Прямое совпадение
        if (characterCache.TryGetValue(characterName, out var character)) return character;

        // 2. Поиск по части имени (если ассет называется Alise_Data, а ищем Alise)
        var partialMatch = characterCache.Values.FirstOrDefault(c => 
            c.name.Contains(characterName, System.StringComparison.OrdinalIgnoreCase));
        
        if (partialMatch != null) return partialMatch;

        return null;
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }
}